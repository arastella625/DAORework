using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.Application.Abstractions;

/// <summary>
/// DAORework's own store of save backups, one folder per profile under the app-data folder. It only ever reads the
/// source saves and only ever writes or deletes inside its own folder (the Phase 1 exit gate). Putting saves back is
/// <see cref="ISavesFolderWriter"/>'s (ADR-0068).
/// </summary>
public interface ISaveBackupStore
{
    /// <summary>Copies <paramref name="files"/> into a new zip. A failure leaves nothing behind.</summary>
    /// <param name="profileName">The profile whose folder of backups it goes in.</param>
    /// <param name="files">The saves.</param>
    /// <param name="putBack">For a backup taken before a put-back, what that is about to do; null for any other.</param>
    /// <param name="cancellationToken">Stops the copy.</param>
    Task<Result<SaveBackup>> CreateAsync(string profileName, IReadOnlyList<SaveFile> files, SaveBackupManifest? putBack = null, CancellationToken cancellationToken = default);

    /// <summary>The profile's backups, newest first.</summary>
    Task<IReadOnlyList<SaveBackup>> ListAsync(string profileName, CancellationToken cancellationToken = default);

    Task DeleteAsync(SaveBackup backup, CancellationToken cancellationToken = default);

    /// <summary>The folder the profile's backups are kept in, which may not exist yet.</summary>
    string FolderOf(string profileName);
}
