using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Apply;
using DAORework.Core.Profiles;
using DAORework.Core.Saves;
using Microsoft.Extensions.Logging;

namespace DAORework.Application.Saves;

/// <summary>
/// Writes the saves folder, the only class that does (ADR-0068 §3, §4). The note that it has started is written before
/// the first file and goes after the last, and every step is safe to repeat, so finishing one that stopped is the same as
/// running it. The game is asked about before the note and before each file, as it writes saves while it runs.
/// </summary>
public sealed class SavesPutBackRunner(ISavesFolderWriter writer, ISavesPutBackJournalStore journals, IGameProcesses game, ILogger<SavesPutBackRunner> logger)
{
    /// <summary>Notes that a put-back starts. Nothing has been written to the saves folder when this fails.</summary>
    public async Task<Result> StartAsync(RuntimeProfile profile, SavesPutBackJournal journal, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (game.IsGameRunning(profile))
        {
            return Result.Failure(PutBackErrors.GameRunning);
        }

        try
        {
            return await journals.TryStartAsync(profile.Name, journal, cancellationToken) ? Result.Success() : Result.Failure(PutBackErrors.Unfinished);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Failed("Couldn't put the saves back: DAORework's own folder couldn't be written.", exception);
        }
    }

    /// <summary>Clears what the put-back that stopped left half written, then runs <paramref name="work"/>.</summary>
    public async Task<Result> SettleAsync(OpenPutBack work, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(work);
        if (game.IsGameRunning(work.Folder.Profile))
        {
            return Result.Failure(PutBackErrors.GameRunning);
        }

        var cleared = writer.RemoveLeftovers(work.Folder.Characters, work.Touched);
        return cleared.IsFailure ? cleared : await RunAsync(work, cancellationToken: cancellationToken);
    }

    /// <summary>Puts every file in place, takes away what goes, then ends the note.</summary>
    public async Task<Result> RunAsync(OpenPutBack work, IProgress<ChangeSteps>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(work);
        var (characters, plan) = (work.Folder.Characters, work.Plan);
        var steps = plan.Writes.Select(file => (Func<Task<Result>>)(() => writer.WriteAsync(characters, file, () => work.Backup.Open(file.Entry), cancellationToken)))
            .Concat(plan.Removals.Select(file => (Func<Task<Result>>)(() => writer.RemoveAsync(characters, file, cancellationToken))))
            .ToList();
        for (var done = 0; done < steps.Count; done++)
        {
            var step = game.IsGameRunning(work.Folder.Profile) ? Result.Failure(PutBackErrors.GameRunning) : await steps[done]();
            if (step.Error is { } error)
            {
                return Result.Failure(error);
            }

            progress?.Report(new ChangeSteps(done + 1, steps.Count));
        }

        try
        {
            await journals.EndAsync(work.Folder.BackupsProfile, plan.IsUndo ? plan.BackupFile : null, cancellationToken);
            return Result.Success();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Failed("Your saves are all in place, but DAORework couldn't note that it's done. Finish putting them back.", exception);
        }
    }

    /// <summary>
    /// Moves the note of one that can't be settled out of the way. No save changes. What it left half written goes too, if it
    /// can: such a file does no harm, and no backup takes it.
    /// </summary>
    /// <param name="folder">The profile's saves, and the put-back in their way.</param>
    /// <param name="characters">The folder that put-back was writing.</param>
    /// <param name="halfWritten">The saves it left half written there.</param>
    /// <param name="cancellationToken">Stops it.</param>
    public async Task<Result> SetAsideAsync(SavesFolder folder, string characters, IReadOnlyList<string> halfWritten, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(folder);
        try
        {
            await journals.SetAsideAsync(folder.BackupsProfile, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Failed("DAORework's own folder couldn't be written, so nothing was changed. Try again.", exception);
        }

        if (!game.IsGameRunning(folder.Profile) && writer.RemoveLeftovers(characters, halfWritten).Error is { } error)
        {
            logger.LogWarning("A half-written save couldn't be removed: {Message} {Cause}", error.Message, error.Cause);
        }

        return Result.Success();
    }

    private static Result Failed(string message, Exception exception) =>
        Result.Failure(new Error(DiagnosticCodes.SavePutBackFailed, message) { Cause = exception.Message });
}
