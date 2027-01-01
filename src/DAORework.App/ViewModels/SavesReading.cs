using DAORework.Application.Saves;
using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.App.ViewModels;

/// <summary>What Saves reads each time it's shown: the backups, and the saves counted against the newest. Grouped so the page stays within five dependencies.</summary>
public sealed class SavesReading(ListSaveBackups backups, CountSavesNotBackedUp count)
{
    /// <summary>Reads both off the window's thread (ADR-0061); each can fail without the other.</summary>
    public async Task<(Result<IReadOnlyList<SaveBackup>> Backups, Result<SavesNotBackedUp> Count)> ReadAsync(ListSaveBackupsRequest request, CancellationToken cancellationToken = default)
    {
        var listed = await Task.Run(() => backups.ExecuteAsync(request, cancellationToken), cancellationToken);
        return (listed, await Task.Run(() => count.ExecuteAsync(request, cancellationToken), cancellationToken));
    }
}
