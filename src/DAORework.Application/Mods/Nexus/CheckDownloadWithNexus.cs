using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Nexus;

namespace DAORework.Application.Mods.Nexus;

/// <summary>
/// <i>Check with Nexus</i> (ADR-0074): asks whether Nexus holds the same file as a download, once per press, and keeps
/// the answer with its date. Sends nothing without the player's yes, or while Nexus wants no more questions.
/// </summary>
public sealed class CheckDownloadWithNexus
{
    private readonly INexusFileLookup _lookup;
    private readonly INexusCheckStore _store;
    private readonly TimeProvider _clock;

    public CheckDownloadWithNexus(INexusFileLookup lookup, INexusCheckStore store, TimeProvider clock)
    {
        _lookup = lookup;
        _store = store;
        _clock = clock;
    }

    public async Task<Result<NexusAnswer>> ExecuteAsync(DownloadedFile download, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(download);
        if (!(await _store.LoadAsync(cancellationToken)).TryGetValue(out var checks, out var error))
        {
            return Result.Failure<NexusAnswer>(error);
        }

        if (!checks.Allowed)
        {
            return Result.Failure<NexusAnswer>(new Error(DiagnosticCodes.NexusNotAllowed, "Checking with Nexus is off. Turn it on in Settings."));
        }

        if (checks.WaitAt(_clock.GetUtcNow()) is { } left)
        {
            return SlowDown(left);
        }

        if (!(await _lookup.FindAsync(download.Md5, cancellationToken)).TryGetValue(out var reply, out error))
        {
            return Result.Failure<NexusAnswer>(error);
        }

        return await KeepAsync(download, reply, cancellationToken);
    }

    // Read again, not taken from before the question: the player may have turned this off while Nexus was answering.
    private async Task<Result<NexusAnswer>> KeepAsync(DownloadedFile download, NexusReply reply, CancellationToken cancellationToken)
    {
        if (!(await _store.LoadAsync(cancellationToken)).TryGetValue(out var checks, out var error))
        {
            return Result.Failure<NexusAnswer>(error);
        }

        var now = _clock.GetUtcNow();
        if (reply.Wait is { } asked)
        {
            var wait = asked < NexusChecks.LongestWait ? asked : NexusChecks.LongestWait;
            await _store.SaveAsync(checks with { AskAgainAtUtc = now + wait }, cancellationToken);
            return SlowDown(wait);
        }

        var answer = NexusMatch.Answer(download, reply.Files, now);
        var answers = new Dictionary<string, NexusAnswer>(checks.Answers, StringComparer.Ordinal) { [download.Md5] = answer };
        await _store.SaveAsync(checks with { Answers = answers, AskAgainAtUtc = null }, cancellationToken);
        return Result.Success(answer);
    }

    private static Result<NexusAnswer> SlowDown(TimeSpan wait) =>
        Result.Failure<NexusAnswer>(new Error(DiagnosticCodes.NexusSlowDown, NexusWords.SlowDown(wait)));
}
