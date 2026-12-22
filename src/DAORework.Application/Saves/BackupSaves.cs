using System.IO.Abstractions;
using DAORework.Application.Abstractions;
using DAORework.Application.Mods;
using DAORework.Application.Profiles;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>
/// Copies every file under the profile's <c>Characters</c> folder into a new backup, then applies retention.
/// The saves folder is only read here, and only a put-back writes it (ADR-0068), so none is made while one is unfinished:
/// it would hold a mix of two sets of saves. Retention only deletes DAORework's own older backups, and only after the new one exists.
/// </summary>
public sealed class BackupSaves
{
    private readonly GetProfile _getProfile;
    private readonly ISaveBackupStore _store;
    private readonly IFileSystem _fileSystem;
    private readonly IKnownFolders _knownFolders;
    private readonly ISavesPutBackJournalStore _journals;

    public BackupSaves(GetProfile getProfile, ISaveBackupStore store, IFileSystem fileSystem, IKnownFolders knownFolders, ISavesPutBackJournalStore journals)
    {
        _getProfile = getProfile;
        _store = store;
        _fileSystem = fileSystem;
        _knownFolders = knownFolders;
        _journals = journals;
    }

    public async Task<Result<SaveBackupResult>> ExecuteAsync(BackupSavesRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!SaveBackupRetention.Create(request.KeepLatest).TryGetValue(out var retention, out var retentionError))
        {
            return Result.Failure<SaveBackupResult>(retentionError);
        }

        if (!(await _getProfile.ExecuteAsync(new GetProfileRequest(request.ProfileName), cancellationToken)).TryGetValue(out var profile, out var profileError))
        {
            return Result.Failure<SaveBackupResult>(profileError);
        }

        if (await _journals.LoadAsync(profile.Name, cancellationToken) is not null)
        {
            return Result.Failure<SaveBackupResult>(PutBackErrors.Unfinished);
        }

        var characters = GamePaths.CharactersDirectory(DocumentsDirectoryResolver.Resolve(profile, _knownFolders));
        var files = SaveFolderFiles.In(_fileSystem, characters);
        if (files.Count == 0)
        {
            return Result.Failure<SaveBackupResult>(new Error(
                DiagnosticCodes.SaveBackupNothingToBackUp,
                $"There are no saves to back up in {characters}.",
                "Saves appear there once you have played and saved; check the profile's documents folder if you have."));
        }

        if (!(await _store.CreateAsync(profile.Name, files, cancellationToken: cancellationToken)).TryGetValue(out var backup, out var backupError))
        {
            return Result.Failure<SaveBackupResult>(backupError);
        }

        var expired = retention.Expired(await _store.ListAsync(profile.Name, cancellationToken));
        foreach (var old in expired)
        {
            await _store.DeleteAsync(old, cancellationToken);
        }

        return Result.Success(new SaveBackupResult(backup, files.Count, files.Sum(f => f.SizeBytes), expired));
    }
}
