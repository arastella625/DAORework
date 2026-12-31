using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Nexus;
using Microsoft.Extensions.Logging;

namespace DAORework.Infrastructure.Nexus;

/// <summary>
/// The one class that goes online (ADR-0074 §6), and only in the test build for Nexus: one <c>https</c> request to
/// Nexus's API, with the MD5, the app's name and version, and the tester's key. The answer is untrusted: it has a time
/// and a size limit, redirects and cookies are off, and only known fields are read. Neither the key nor the answer is logged.
/// </summary>
public sealed class NexusModsClient : INexusFileLookup, IDisposable
{
    private const int MaxAnswerBytes = 1024 * 1024;

    // Only when Nexus says slow down without saying for how long.
    private static readonly TimeSpan _usualWait = TimeSpan.FromMinutes(15);
    private static readonly Uri _api = new("https://api.nexusmods.com/v2/graphql");
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { NumberHandling = JsonNumberHandling.AllowReadingFromString, MaxDepth = 16 };

    private readonly NexusPersonalKey _key;
    private readonly TimeProvider _clock;
    private readonly ILogger<NexusModsClient> _logger;
    private readonly HttpClient _http;

    public NexusModsClient(NexusPersonalKey key, TimeProvider clock, ILogger<NexusModsClient> logger)
        : this(key, clock, logger, new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false })
    {
    }

    /// <summary>For tests: Nexus is whatever <paramref name="handler"/> answers.</summary>
    public NexusModsClient(NexusPersonalKey key, TimeProvider clock, ILogger<NexusModsClient> logger, HttpMessageHandler handler)
    {
        _key = key;
        _clock = clock;
        _logger = logger;
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20), MaxResponseContentBufferSize = MaxAnswerBytes };
        var version = typeof(NexusModsClient).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
        _http.DefaultRequestHeaders.Add("Application-Name", "DAORework");
        _http.DefaultRequestHeaders.Add("Application-Version", version);
        _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("DAORework", version));
    }

    public async Task<Result<NexusReply>> FindAsync(string md5, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(md5);
        if (!_key.IsUsable)
        {
            return KeyRefused("Close this, type your personal API key in the box at the top of the window, then check again.");
        }

        try
        {
            using var request = Request(md5);
            using var response = await _http.SendAsync(request, cancellationToken);
            return response.StatusCode switch
            {
                HttpStatusCode.OK => Read(await response.Content.ReadAsByteArrayAsync(cancellationToken)),
                HttpStatusCode.TooManyRequests => Result.Success(new NexusReply([], WaitOf(response.Headers.RetryAfter))),
                HttpStatusCode.Unauthorized => KeyRefused("Nexus didn't accept that API key. Copy it again from your Nexus account's API page."),
                _ => Unreachable($"status {(int)response.StatusCode}"),
            };
        }
        catch (HttpRequestException exception)
        {
            return Unreachable(exception.HttpRequestError.ToString());
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Unreachable("no answer in time");
        }
        catch (JsonException)
        {
            return Unreachable("an answer in another shape");
        }
    }

    public void Dispose() => _http.Dispose();

    private static Result<NexusReply> KeyRefused(string message) => Result.Failure<NexusReply>(new Error(DiagnosticCodes.NexusKeyRefused, message));

    private static NexusFile? FileOf(Hash hash) =>
        hash.ModFile is { Name: { } name, Game.DomainName: { } game } file && (file.SizeInBytes ?? hash.FileSize) is { } size
            ? new NexusFile(game, file.ModId, name, file.Version ?? string.Empty, size, file.Date) { ScanStatus = file.ScannedV2, Category = file.Category, PageStatus = file.Mod?.Status }
            : null;

    private HttpRequestMessage Request(string md5)
    {
        const string query = "query($md5s:[String!]!){fileHashes(md5s:$md5s){fileSize modFile{modId name version sizeInBytes date category scannedV2 game{domainName} mod{status}}}}";
        var body = JsonSerializer.SerializeToUtf8Bytes(new { query, variables = new { md5s = new[] { md5 } } });
        var request = new HttpRequestMessage(HttpMethod.Post, _api) { Content = new ByteArrayContent(body) };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        request.Headers.Add("apikey", _key.Value);
        return request;
    }

    private Result<NexusReply> Read(byte[] answer) =>
        JsonSerializer.Deserialize<Reply>(answer, _json)?.Data?.FileHashes is { } hashes
            ? Result.Success(new NexusReply([.. hashes.OfType<Hash>().Select(FileOf).OfType<NexusFile>()]))
            : Unreachable("an answer without files");

    private TimeSpan WaitOf(RetryConditionHeaderValue? retry)
    {
        var wait = retry?.Delta ?? (retry?.Date - _clock.GetUtcNow());
        return wait > TimeSpan.Zero ? wait.Value : _usualWait;
    }

    private Result<NexusReply> Unreachable(string why)
    {
        _logger.LogWarning("Nexus gave no usable answer: {Why}", why);
        return Result.Failure<NexusReply>(new Error(DiagnosticCodes.NexusUnreachable, "Couldn't reach Nexus. Try again later."));
    }

    private sealed record Reply(Payload? Data);

    private sealed record Payload(IReadOnlyList<Hash?>? FileHashes);

    private sealed record Hash(long? FileSize, HashedFile? ModFile);

    private sealed record HashedFile(int ModId, string? Name, string? Version, long? SizeInBytes, long Date, string? Category, string? ScannedV2, HashedGame? Game, HashedMod? Mod);

    private sealed record HashedGame(string? DomainName);

    private sealed record HashedMod(string? Status);
}
