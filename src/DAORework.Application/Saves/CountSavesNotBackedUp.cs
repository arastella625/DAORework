using System.IO.Abstractions;
using DAORework.Application.Abstractions;
using DAORework.Application.Mods;
using DAORework.Application.Profiles;
using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>
/// Counts the profile's saves, and those saved since its newest backup, for the top of Saves (M5). A save counts as
/// not backed up when its file was written after that backup was made. The saves folder is only read.
/// </summary>
public sealed class CountSavesNotBackedUp
{
    private readonly GetProfile _getProfile;
    private readonly ISaveBackupStore _store;
    private readonly IFileSystem _fileSystem;
    private readonly IKnownFolders _knownFolders;

    public CountSavesNotBackedUp(GetProfile getProfile, ISaveBackupStore store, IFileSystem fileSystem, IKnownFolders knownFolders)
    {
        _getProfile = getProfile;
        _store = store;
        _fileSystem = fileSystem;
        _knownFolders = knownFolders;
    }

    public async Task<Result<SavesNotBackedUp>> ExecuteAsync(ListSaveBackupsRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!(await _getProfile.ExecuteAsync(new GetProfileRequest(request.ProfileName), cancellationToken)).TryGetValue(out var profile, out var error))
        {
            return Result.Failure<SavesNotBackedUp>(error);
        }

        var characters = GamePaths.CharactersDirectory(DocumentsDirectoryResolver.Resolve(profile, _knownFolders));
        var saves = _fileSystem.Directory.Exists(characters)
            ? _fileSystem.Directory.EnumerateFiles(characters, "*", SearchOption.AllDirectories).Where(SaveGames.IsSave).ToList()
            : [];
        var backups = await _store.ListAsync(profile.Name, cancellationToken);
        var newest = backups.Count == 0 ? null : backups[0]; // Newest first.
        var notBackedUp = newest is null ? saves.Count : saves.Count(save => _fileSystem.File.GetLastWriteTimeUtc(save) > newest.CreatedAtUtc.UtcDateTime);
        return Result.Success(new SavesNotBackedUp(saves.Count, notBackedUp, newest is not null));
    }
}
