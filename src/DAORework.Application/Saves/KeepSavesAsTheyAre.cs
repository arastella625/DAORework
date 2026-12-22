using System.IO.Abstractions;
using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>
/// The way out of a put-back that can be neither finished nor taken back (ADR-0068, amended): its note can't be made out,
/// or it was in another folder. No save changes; the note is moved aside, so Saves works again and both backups can be
/// put back like any other.
/// </summary>
public sealed class KeepSavesAsTheyAre(HoldSavesFolder hold, ISavesFolderLock locks, IFileSystem fileSystem, SavesPutBackRunner runner)
{
    public async Task<Result> ExecuteAsync(KeepSavesAsTheyAreRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!(await hold.ExecuteAsync(request.ProfileName, cancellationToken)).TryGetValue(out var held, out var error))
        {
            return Result.Failure(error);
        }

        using (held)
        {
            try
            {
                return held.Folder.Unfinished switch
                {
                    null => Result.Failure(PutBackErrors.NothingUnfinished),
                    { CanSettle: true } => Result.Failure(PutBackErrors.Unfinished),
                    { Journal: { } journal } => await ElsewhereAsync(held.Folder, journal.SavesFolder, cancellationToken),
                    _ => await SetAsideAsync(held.Folder, held.Folder.Characters, cancellationToken),
                };
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return Result.Failure(PutBackErrors.CantLook(exception.Message));
            }
        }
    }

    // The folder it was in has a lock of its own: a put-back may be running there right now.
    private async Task<Result> ElsewhereAsync(SavesFolder folder, string characters, CancellationToken cancellationToken)
    {
        using var other = locks.TryTake(characters);
        return other is null ? Result.Failure(PutBackErrors.Busy) : await SetAsideAsync(folder, characters, cancellationToken);
    }

    private Task<Result> SetAsideAsync(SavesFolder folder, string characters, CancellationToken cancellationToken)
    {
        const string HalfWritten = SaveBackupEntryRules.UnfinishedSuffix;
        var found = fileSystem.Directory.Exists(characters) ? fileSystem.Directory.EnumerateFiles(characters, "*" + HalfWritten, SearchOption.AllDirectories) : [];
        var halfWritten = found.Select(path => Path.GetRelativePath(characters, path)[..^HalfWritten.Length].Replace(Path.DirectorySeparatorChar, '/')).ToList();
        return runner.SetAsideAsync(folder, characters, halfWritten, cancellationToken);
    }
}
