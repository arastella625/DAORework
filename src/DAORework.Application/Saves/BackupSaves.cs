using System.IO.Abstractions;
using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>
/// Copies every save under the profile's <c>Characters</c> folder into a new backup, then removes older ones. The saves
/// folder is only read here, and only a put-back writes it (ADR-0068), so none is made while one is running or unfinished:
/// it would hold a mix of two sets of saves. A program or a shortcut among the saves is left out and named, as a backup
/// holding one could never be put back.
/// </summary>
public sealed class BackupSaves(HoldSavesFolder hold, IFileSystem fileSystem, ISaveBackupStore store, ExpireSaveBackups expire)
{
    public async Task<Result<SaveBackupResult>> ExecuteAsync(BackupSavesRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!SaveBackupRetention.Create(request.KeepLatest).TryGetValue(out var retention, out var error))
        {
            return Result.Failure<SaveBackupResult>(error);
        }

        if (!(await hold.ExecuteAsync(request.ProfileName, cancellationToken)).TryGetValue(out var held, out error))
        {
            return Result.Failure<SaveBackupResult>(error);
        }

        using (held)
        {
            if (held.Folder.Unfinished is { } unfinished)
            {
                return Result.Failure<SaveBackupResult>(PutBackErrors.StoppedBy(unfinished));
            }

            try
            {
                return await BackUpAsync(held.Folder, retention, cancellationToken);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return Result.Failure<SaveBackupResult>(PutBackErrors.CantLook(exception.Message));
            }
        }
    }

    private async Task<Result<SaveBackupResult>> BackUpAsync(SavesFolder folder, SaveBackupRetention retention, CancellationToken cancellationToken)
    {
        var (files, programs) = await SavesAndPrograms.SplitAsync(fileSystem, SaveFolderFiles.In(fileSystem, folder.Characters), cancellationToken);
        if (files.Count == 0)
        {
            return Result.Failure<SaveBackupResult>(new Error(
                DiagnosticCodes.SaveBackupNothingToBackUp,
                $"There are no saves to back up in {folder.Characters}.",
                "Saves appear there once you have played and saved; check the profile's documents folder if you have."));
        }

        if (!(await store.CreateAsync(folder.Profile.Name, files, cancellationToken: cancellationToken)).TryGetValue(out var backup, out var error))
        {
            return Result.Failure<SaveBackupResult>(error);
        }

        var expired = await expire.ExecuteAsync(folder.Profile.Name, retention, cancellationToken);
        return Result.Success(new SaveBackupResult(backup, files.Count, files.Sum(f => f.SizeBytes), expired) { LeftOut = [.. programs.Select(file => file.RelativePath)] });
    }
}
