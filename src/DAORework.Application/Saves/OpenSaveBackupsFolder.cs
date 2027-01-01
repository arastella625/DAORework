using System.IO.Abstractions;
using DAORework.Application.Abstractions;
using DAORework.Application.Profiles;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;

namespace DAORework.Application.Saves;

/// <summary>
/// <i>Open folder</i> on Saves (M5): shows the profile's backups in the file manager. Only DAORework's own folder for
/// them is opened, and only once it exists, so nothing but a folder is ever handed to the shell. A link reads
/// <c>%41</c> or <c>..</c> in a name as something else, so one that wouldn't lead back to that folder isn't opened.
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

        var separator = _fileSystem.Path.DirectorySeparatorChar;
        var folder = _fileSystem.Path.GetFullPath(_store.FolderOf(profile.Name)).TrimEnd(separator) + separator; // A folder, never a file.
        if (!_fileSystem.Directory.Exists(folder))
        {
            return Result.Failure(new Error(DiagnosticCodes.SaveBackupFolderMissing, "There's no folder of backups yet.", "Back up your saves, and it's made."));
        }

        var link = new Uri(folder);
        return string.Equals(link.LocalPath, folder, StringComparison.OrdinalIgnoreCase)
            ? _launcher.Open(link)
            : Result.Failure(new Error(DiagnosticCodes.SaveBackupFolderNotOpened, "This profile's backups can't be opened from here, as its name reads as another folder.", "Open DAORework's save-backups folder from your file manager."));
    }
}
