using System.Net;
using System.Net.Http.Headers;
using System.Text;
using DAORework.Application.Abstractions;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Nexus;
using DAORework.Infrastructure.Nexus;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DAORework.Infrastructure.Tests.Nexus;

/// <summary>What is sent to Nexus, and how little its answer is trusted (ADR-0074 §2 and §6). Never the real Nexus.</summary>
public sealed class NexusModsClientTests : HttpMessageHandler, ILogger<NexusModsClient>
{
    private const string Key = "made-up-key-123==";
    private const string Md5 = "0123456789abcdef0123456789abcdef";

    // As Nexus answered on 2026-12-30: sizes as text, a hash whose file is gone.
    private const string Found = """
        {"data":{"fileHashes":[{"fileSize":"5","modFile":null},{"fileSize":"71938","modFile":{"modId":5094,"name":"Mage Origin DT","version":"1.0",
        "sizeInBytes":"71938","date":1566393735,"category":"MAIN","scannedV2":"VERIFIED","game":{"domainName":"dragonage"},"mod":{"status":"published"},"extra":[1]}}]}}
        """;

    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero));
    private readonly List<string> _log = [];
    private readonly List<(HttpRequestMessage Request, string Body)> _sent = [];
    private readonly NexusPersonalKey _key = new() { Value = Key };
    private Func<HttpResponseMessage> _answer = () => Json(Found);

    [Fact]
    public async Task Find_SendsOnlyTheMd5TheAppAndTheKey_ToNexusOverHttps()
    {
        var reply = (await FindAsync()).Value;

        var (request, body) = Assert.Single(_sent);
        Assert.Equal("https://api.nexusmods.com/v2/graphql", request.RequestUri!.ToString());
        Assert.Equal(["Application-Name", "Application-Version", "User-Agent", "apikey"], request.Headers.Select(h => h.Key).Order(StringComparer.Ordinal));
        Assert.Equal(Key, Assert.Single(request.Headers.GetValues("apikey")));
        Assert.EndsWith($$$"""  "variables":{"md5s":["{{{Md5}}}"]}}""".Trim(), body, StringComparison.Ordinal);
        Assert.DoesNotContain(Key, body, StringComparison.Ordinal);
        Assert.Equal(new NexusFile("dragonage", 5094, "Mage Origin DT", "1.0", 71938, 1566393735) { ScanStatus = "VERIFIED", Category = "MAIN", PageStatus = "published" }, Assert.Single(reply.Files));
    }

    [Theory]
    [InlineData("")]
    [InlineData("two words")]
    [InlineData("line\nbreak")]
    [InlineData("kéy")]
    public async Task Find_WithoutAUsableKey_SendsNothing(string key)
    {
        _key.Value = key;

        Assert.Equal(DiagnosticCodes.NexusKeyRefused, (await FindAsync()).Error!.Code);
        Assert.Empty(_sent);
    }

    [Fact]
    public async Task Find_KeyRefused_SaysSo()
    {
        _answer = () => new HttpResponseMessage(HttpStatusCode.Unauthorized);

        Assert.Equal(DiagnosticCodes.NexusKeyRefused, (await FindAsync()).Error!.Code);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("""{"data":null,"errors":[{"message":"no"}]}""")]
    [InlineData("""{"data":{"fileHashes":"no"}}""")]
    [InlineData("""{"data":{"fileHashes":[{"fileSize":"lots"}]}}""")]
    public async Task Find_AnAnswerInAnotherShape_IsNoAnswer(string body)
    {
        _answer = () => Json(body);

        Assert.Equal(DiagnosticCodes.NexusUnreachable, (await FindAsync()).Error!.Code);
    }

    [Theory]
    [InlineData(HttpStatusCode.Found)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Find_ARedirectOrAnError_IsNoAnswer(HttpStatusCode status)
    {
        _answer = () => new HttpResponseMessage(status) { Headers = { Location = new Uri("https://example.com/") } };

        Assert.Equal(DiagnosticCodes.NexusUnreachable, (await FindAsync()).Error!.Code);
        Assert.Single(_sent);
    }

    [Fact]
    public async Task Find_AnAnswerOverTheLimit_IsNoAnswer()
    {
        _answer = () => Json(new string(' ', (1024 * 1024) + 1) + Found);

        Assert.Equal(DiagnosticCodes.NexusUnreachable, (await FindAsync()).Error!.Code);
    }

    [Fact]
    public async Task Find_NoConnection_IsNoAnswer()
    {
        _answer = () => throw new HttpRequestException("no such host");

        Assert.Equal("Couldn't reach Nexus. Try again later.", (await FindAsync()).Error!.Message);
    }

    [Fact]
    public async Task Find_ToldToSlowDown_GivesTheWaitNexusAskedFor()
    {
        _answer = () => Slow(new RetryConditionHeaderValue(TimeSpan.FromSeconds(660)));
        var seconds = (await FindAsync()).Value.Wait;
        _answer = () => Slow(new RetryConditionHeaderValue(_clock.GetUtcNow().AddMinutes(3)));
        var date = (await FindAsync()).Value.Wait;
        _answer = () => Slow(null);
        var unsaid = (await FindAsync()).Value.Wait;

        Assert.Equal([TimeSpan.FromMinutes(11), TimeSpan.FromMinutes(3), TimeSpan.FromMinutes(15)], [seconds, date, unsaid]);
    }

    [Fact]
    public async Task Find_WhateverHappens_TheKeyAndTheMd5AreNeverLogged()
    {
        foreach (var answer in new Func<HttpResponseMessage>[] { () => Json("no"), () => new HttpResponseMessage(HttpStatusCode.Unauthorized), () => throw new HttpRequestException(Key) })
        {
            _answer = answer;
            await FindAsync();
        }

        Assert.NotEmpty(_log);
        Assert.DoesNotContain(_log, l => l.Contains(Key, StringComparison.Ordinal) || l.Contains(Md5, StringComparison.Ordinal));
        Assert.DoesNotContain(Key, _key.ToString(), StringComparison.Ordinal);
    }

    IDisposable? ILogger.BeginScope<TState>(TState state) => null;

    bool ILogger.IsEnabled(LogLevel logLevel) => true;

    void ILogger.Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        _log.Add($"{formatter(state, exception)} {exception}");

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        _sent.Add((request, await request.Content!.ReadAsStringAsync(cancellationToken)));
        return _answer();
    }

    private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static HttpResponseMessage Slow(RetryConditionHeaderValue? retry) => new(HttpStatusCode.TooManyRequests) { Headers = { RetryAfter = retry } };

    private Task<DAORework.Core.Common.Result<NexusReply>> FindAsync() => new NexusModsClient(_key, _clock, this, this).FindAsync(Md5);
}
