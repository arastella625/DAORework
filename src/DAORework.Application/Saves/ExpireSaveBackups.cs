using DAORework.Application.Abstractions;
using DAORework.Core.Saves;
using Microsoft.Extensions.Logging;

namespace DAORework.Application.Saves;

/// <summary>
/// Deletes a profile's older backups once a new one is there (P1-05), but none that a kept put-back needs to be undone
/// (ADR-0068 §4). One that can't be deleted now stays until the next backup.
/// </summary>
public sealed class ExpireSaveBackups(ISaveBackupStore store, ISaveBackupReader reader, ILogger<ExpireSaveBackups> logger)
{
    /// <returns>The backups that were deleted.</returns>
    public async Task<IReadOnlyList<SaveBackup>> ExecuteAsync(string profileName, SaveBackupRetention retention, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(retention);
        var backups = await store.ListAsync(profileName, cancellationToken);
        var deleted = new List<SaveBackup>();
        foreach (var old in retention.Expired(backups, await PutBackFromAsync(profileName, backups, cancellationToken)))
        {
            try
            {
                await store.DeleteAsync(old, cancellationToken);
                deleted.Add(old);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(exception, "The old backup {Backup} couldn't be removed.", old.FileName); // A preview may have it open.
            }
        }

        return deleted;
    }

    // One that can't be read can't be undone either, so it needs nothing kept.
    private async Task<Dictionary<string, string>> PutBackFromAsync(string profileName, IReadOnlyList<SaveBackup> backups, CancellationToken cancellationToken)
    {
        var from = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var before in backups.Where(b => b.Kind == SaveBackupKind.BeforePutBack))
        {
            if ((await reader.OpenAsync(profileName, before.FileName, cancellationToken)).TryGetValue(out var backup, out _))
            {
                using (backup)
                {
                    if (backup.Manifest.PutBackFrom is { } name)
                    {
                        from[before.FileName] = name;
                    }
                }
            }
        }

        return from;
    }
}
