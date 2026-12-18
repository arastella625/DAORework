using System.IO.Abstractions;
using DAORework.Application.Abstractions;
using DAORework.Application.Profiles;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;

namespace DAORework.Application.Saves;

/// <summary>
/// <i>Open folder</i> on Saves (M5): shows the profile's backups in the file manager. Only DAORework's own folder for
/// them is opened, and only once it exists, so nothing but a folder is ever handed to the shell.
/// </summary>
public sealed class OpenSaveBackupsFolder
{
    private readonly GetProfile _getProfile;
    private readonly ISaveBackupStore _store;
    private readonly IFileSystem _fileSystem;
    private readonly IUriLauncher _launcher;

    public OpenSaveBackupsFolder(GetProfile getProfile, ISaveBackupStore store, IFileSystem fileSystem, IUriLauncher launcher)
    {
        _getProfile = getProfile;
        _store = store;
        _fileSystem = fileSystem;
        _launcher = launcher;
    }

    public async Task<Result> ExecuteAsync(ListSaveBackupsRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!(await _getProfile.ExecuteAsync(new GetProfileRequest(request.ProfileName), cancellationToken)).TryGetValue(out var profile, out var error))
        {
            return Result.Failure(error);
        }

        var folder = _fileSystem.Path.GetFullPath(_store.FolderOf(profile.Name));
        return _fileSystem.Directory.Exists(folder)
            ? _launcher.Open(new Uri(folder.TrimEnd(_fileSystem.Path.DirectorySeparatorChar) + _fileSystem.Path.DirectorySeparatorChar)) // Ends in a separator: a folder, never a file.
            : Result.Failure(new Error(DiagnosticCodes.SaveBackupFolderMissing, $"There's no folder of backups yet at {folder}.", "Back up your saves, and it's made."));
    }
}
