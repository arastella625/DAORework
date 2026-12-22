using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>
/// Puts a backup's saves back, or undoes that (ADR-0068 §3), with the saves folder held throughout: everything is read again and has to be as agreed, the saves
/// there now are backed up, and only then is the saves folder written.
/// </summary>
public sealed class PutSavesBack(HoldSavesFolder hold, ReadSavesPutBack read, BackUpBeforePutBack backUp, SavesPutBackRunner runner, IGameProcesses game)
{
    /// <returns>What was done, or why nothing was, or that it stopped part way.</returns>
    public async Task<Result<SavesPutBackPlan>> ExecuteAsync(PutSavesBackRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!(await hold.ExecuteAsync(request.ProfileName, cancellationToken)).TryGetValue(out var held, out var error))
        {
            return Result.Failure<SavesPutBackPlan>(error);
        }

        using (held)
        {
            return held.Folder.Unfinished is { } unfinished
                ? Result.Failure<SavesPutBackPlan>(PutBackErrors.StoppedBy(unfinished))
                : await PutBackAsync(held.Folder, request, cancellationToken);
        }
    }

    private async Task<Result<SavesPutBackPlan>> PutBackAsync(SavesFolder folder, PutSavesBackRequest request, CancellationToken cancellationToken)
    {
        if (game.IsGameRunning(folder.Profile))
        {
            return Result.Failure<SavesPutBackPlan>(PutBackErrors.GameRunning);
        }

        var agreed = request.Agreed;
        if (!(await read.ExecuteAsync(folder, new PutBackSources(agreed.BackupFile, agreed.IsUndo), cancellationToken)).TryGetValue(out var work, out var error))
        {
            return Result.Failure<SavesPutBackPlan>(error);
        }

        using (work)
        {
            var done = work.Plan.IsSameAs(agreed) ? await RunAsync(work, request, cancellationToken) : Result.Failure(PutBackErrors.Changed);
            return done.Error is { } wrong ? Result.Failure<SavesPutBackPlan>(wrong) : Result.Success(work.Plan);
        }
    }

    private async Task<Result> RunAsync(OpenPutBack work, PutSavesBackRequest request, CancellationToken cancellationToken)
    {
        if (work.Plan.IsEmpty)
        {
            return work.Plan.IsUndo ? await EndLineAsync(work, cancellationToken) : Result.Success();
        }

        if (!(await backUp.ExecuteAsync(work, cancellationToken)).TryGetValue(out var before, out var error))
        {
            return Result.Failure(error);
        }

        var journal = new SavesPutBackJournal(work.Backup.FileName, before.FileName, work.Plan.IsUndo) { SavesFolder = work.Folder.RealPath };
        var started = await runner.StartAsync(work.Folder.Profile, journal, cancellationToken);
        if (started.IsFailure)
        {
            await backUp.DiscardAsync(before, cancellationToken);
            return started;
        }

        return await runner.RunAsync(work, request.Progress, cancellationToken);
    }

    // The saves are already as they were, so none is written and none needs a backup first: only its line leaves History,
    // by the note every undo ends with. Stopped in between, either way out of it changes nothing either.
    private async Task<Result> EndLineAsync(OpenPutBack work, CancellationToken cancellationToken)
    {
        var journal = new SavesPutBackJournal(work.Backup.FileName, work.Backup.FileName, IsUndo: true) { SavesFolder = work.Folder.RealPath };
        var started = await runner.StartAsync(work.Folder.Profile, journal, cancellationToken);
        return started.IsFailure ? started : await runner.RunAsync(work, cancellationToken: cancellationToken);
    }
}
