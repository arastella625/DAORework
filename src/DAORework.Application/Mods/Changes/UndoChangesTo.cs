using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Backups;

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

    public UndoChangesTo(IDeploymentRecordStore records, IDeploymentBackupStore backups, RollBackModChange rollBack)
    {
        _records = records;
        _backups = backups;
        _rollBack = rollBack;
    }

    public async Task<Result<RestoreReport>> ExecuteAsync(UndoChangesToRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!(await _records.LoadAsync(request.Folder, cancellationToken)).TryGetValue(out var record, out var error))
        {
            return Result.Failure<RestoreReport>(error);
        }

        var standing = StandingChanges.Of(await _backups.ListAsync(request.Folder, cancellationToken), record);
        var at = standing.ToList().FindIndex(b => string.Equals(b.Id, request.BackupId, StringComparison.OrdinalIgnoreCase));
        if (at < 0 || standing.Take(at + 1).Any(b => b.PreviousRecord is null))
        {
            return Result.Failure<RestoreReport>(new Error(
                DiagnosticCodes.ModBackupNotFound,
                "That change can't be undone from here any more.",
                "Look at History again: it shows the changes that can be undone. Nothing was changed."));
        }

        return await UndoEachAsync(standing.Take(at + 1).Select(b => b.Id).ToList(), request.Folder, cancellationToken);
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
                return Result.Failure<RestoreReport>(done == 0 ? error : error with { Message = $"{error.Message} {Undid(done)}" });
            }

            total = new RestoreReport(total.Restored + report.Restored, total.Removed + report.Removed, [.. total.LeftInPlace, .. report.LeftInPlace]);
        }

        return Result.Success(total);
    }

    private static string Undid(int done) =>
        done == 1 ? "The 1 change made after it was undone first." : $"The {done} changes made after it were undone first.";
}
