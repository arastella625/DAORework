using System.IO.Abstractions;
using DAORework.Application.Abstractions;
using DAORework.Application.Mods;
using DAORework.Application.Profiles;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>
/// Counts the profile's saves, and those saved since its newest backup, for the top of Saves (M5). A save counts as
/// not backed up when its file was written, or copied in, after the newest backup that can be read was made. The saves
/// folder is only read.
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
        if (!Saved(characters).TryGetValue(out var saves, out var unreadable))
        {
            return Result.Failure<SavesNotBackedUp>(unreadable);
        }

        // Newest first. One that can't be read is no backup to count on, so the one before it is.
        var newest = (await _store.ListAsync(profile.Name, cancellationToken)).FirstOrDefault(backup => backup.Saves is not null);
        var notBackedUp = newest is null ? saves.Count : saves.Count(saved => saved > newest.CreatedAtUtc.UtcDateTime);
        return Result.Success(new SavesNotBackedUp(saves.Count, notBackedUp, newest is not null) { NewestIsBeforePutBack = newest?.Kind == SaveBackupKind.BeforePutBack });
    }

    // When each save was written or, if later, copied in: a copy keeps the time it was written, and gets a new one made.
    private Result<List<DateTime>> Saved(string characters)
    {
        try
        {
            return Result.Success(!_fileSystem.Directory.Exists(characters)
                ? []
                : _fileSystem.Directory.EnumerateFiles(characters, "*", SearchOption.AllDirectories)
                    .Where(SaveGames.IsSave)
                    .Select(save => new[] { _fileSystem.File.GetLastWriteTimeUtc(save), _fileSystem.File.GetCreationTimeUtc(save) }.Max())
                    .ToList());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            const string Said = "Your saves couldn't all be read, so it isn't known how many are backed up.";
            const string Advice = "Check that your documents folder is there, then open Saves again.";
            return Result.Failure<List<DateTime>>(new Error(DiagnosticCodes.SavesUnreadable, Said, Advice) { Cause = exception.Message });
        }
    }
}
