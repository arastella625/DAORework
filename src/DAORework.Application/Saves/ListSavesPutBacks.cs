using DAORework.Application.Abstractions;
using DAORework.Application.Profiles;
using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>
/// Every time saves were put back, for History (ADR-0068 §4): each backup taken before one is an entry. It can be undone
/// while the backup its saves came from is there too, as that says which of the files it added are still its own.
/// </summary>
public sealed class ListSavesPutBacks(GetProfile getProfile, ISaveBackupStore store, ISaveBackupReader reader, ISavesPutBackJournalStore journals)
{
    public async Task<Result<SavesPutBacks>> ExecuteAsync(ListSaveBackupsRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!(await getProfile.ExecuteAsync(new GetProfileRequest(request.ProfileName), cancellationToken)).TryGetValue(out var profile, out var error))
        {
            return Result.Failure<SavesPutBacks>(error);
        }

        var backups = await store.ListAsync(profile.Name, cancellationToken);
        var there = backups.Where(b => b.Saves is not null).Select(b => b.FileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var changes = new List<SavesPutBackChange>();
        foreach (var before in backups.Where(b => b.Kind == SaveBackupKind.BeforePutBack))
        {
            var from = await PutBackFromAsync(profile.Name, before, cancellationToken);
            changes.Add(new SavesPutBackChange(before.FileName, before.CreatedAtUtc, SaveBackupNames.MadeAt(from), from is not null && there.Contains(from)));
        }

        return Result.Success(new SavesPutBacks(changes, await journals.LoadAsync(profile.Name, cancellationToken) is not null));
    }

    // Null when the backup can't be read any more, so there's nothing to undo it from.
    private async Task<string?> PutBackFromAsync(string profile, SaveBackup before, CancellationToken cancellationToken)
    {
        if (!(await reader.OpenAsync(profile, before.FileName, cancellationToken)).TryGetValue(out var backup, out _))
        {
            return null;
        }

        using (backup)
        {
            return backup.Manifest.PutBackFrom;
        }
    }
}
