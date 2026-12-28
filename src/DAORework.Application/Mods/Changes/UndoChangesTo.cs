using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Backups;
using DAORework.Core.Mods.Library;

namespace DAORework.Application.Mods.Changes;

/// <summary>
/// <i>Undo to here</i> in History (ADR-0066 §5, P2.11-11): undoes a change and every change to the same folder made
/// since it, newest first, each through <see cref="RollBackModChange"/>. A backup holds only what its own change
/// replaced, so restoring an older one alone would leave the files of the changes made since it in place. The other
/// folder's changes are left alone: undoing a mod leaves a fix made since then as it is.
/// </summary>
public sealed class UndoChangesTo
{
    private readonly IDeploymentRecordStore _records;
    private readonly IDeploymentBackupStore _backups;
    private readonly RollBackModChange _rollBack;
    private readonly IModLibrary _library;

    public UndoChangesTo(IDeploymentRecordStore records, IDeploymentBackupStore backups, RollBackModChange rollBack, IModLibrary library)
    {
        _records = records;
        _backups = backups;
        _rollBack = rollBack;
        _library = library;
    }

    public async Task<Result<RestoreReport>> ExecuteAsync(UndoChangesToRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!(await _records.LoadAsync(request.Folder, cancellationToken)).TryGetValue(out var record, out var error))
        {
            return Result.Failure<RestoreReport>(error);
        }

        var standing = StandingChanges.Of(await _backups.ListAsync(request.Folder, cancellationToken), record);
        var at = standing.ToList().FindIndex(b => SameId(b.Id, request.BackupId));
        var newestMoved = request.NewestId is { } seen && (standing is not [var top, ..] || !SameId(top.Id, seen)); // Made since they were asked.
        if (at < 0 || newestMoved || standing.Take(at + 1).Any(b => b.PreviousRecord is null))
        {
            return Result.Failure<RestoreReport>(new Error(
                DiagnosticCodes.ModBackupNotFound,
                "That change can't be undone from here any more.",
                "Look at History again: it shows the changes that can be undone. Nothing was changed."));
        }

        // A mod one of them goes back to that's gone from the Library is found before anything is touched.
        var chain = standing.Take(at + 1).ToList();
        var library = (await _library.ListAsync(cancellationToken)).Select(e => e.Mod.Id).ToList();
        var removed = chain.SelectMany(b => RemovedMods.Ids(b.PreviousRecord!.ActiveModIds, library)).Distinct(StringComparer.OrdinalIgnoreCase).ToList(); // ! checked above: none is null.
        if (removed.Count > 0)
        {
            return Result.Failure<RestoreReport>(RollBackModChange.NeedsRemoved(removed));
        }

        return await UndoEachAsync([.. chain.Select(b => b.Id)], request.Folder, cancellationToken);
    }

    // Newest first, so each undo finds the record its own change left. One that fails stops the rest, saying how many went.
    private async Task<Result<RestoreReport>> UndoEachAsync(List<string> newestFirst, string folder, CancellationToken cancellationToken)
    {
        var total = new RestoreReport(0, 0, []);
        for (var done = 0; done < newestFirst.Count; done++)
        {
            var undone = await _rollBack.ExecuteAsync(new RollBackModChangeRequest(folder, newestFirst[done]), cancellationToken);
            if (!undone.TryGetValue(out var report, out var error))
            {
                return Result.Failure<RestoreReport>(done == 0 ? error : Partway(error, done, total.LeftInPlace));
            }

            total = new RestoreReport(total.Restored + report.Restored, total.Removed + report.Removed, [.. total.LeftInPlace, .. report.LeftInPlace]);
        }

        return Result.Success(total);
    }

    private static bool SameId(string id, string other) => string.Equals(id, other, StringComparison.OrdinalIgnoreCase);

    // Something was changed by then: the changes made after it are undone, and the files left as the player changed them.
    private static Error Partway(Error error, int done, IReadOnlyList<string> left)
    {
        var undid = done == 1 ? "The 1 change made after it was undone first." : $"The {done} changes made after it were undone first.";
        var kept = left.Count == 0 ? string.Empty : $" Left as they are, since they changed afterwards: {string.Join(", ", left)}.";
        var recommendation = error.Recommendation?.Replace("Nothing was changed.", string.Empty, StringComparison.Ordinal).Trim();
        return error with { Message = $"{error.Message} {undid}{kept}", Recommendation = string.IsNullOrEmpty(recommendation) ? null : recommendation };
    }
}
