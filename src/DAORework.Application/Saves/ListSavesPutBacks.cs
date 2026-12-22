using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>
/// Every time saves were put back, for History (ADR-0068 §4): each backup taken before one is an entry, until it's undone.
/// It can be undone while the backup its saves came from is there too, as that says which of the files it added are still
/// its own. The undo is an entry too, so it can be undone.
/// </summary>
public sealed class ListSavesPutBacks(FindSavesFolder find, ISaveBackupStore store, ISaveBackupReader reader, ISavesPutBackJournalStore journals)
{
    public async Task<Result<SavesPutBacks>> ExecuteAsync(ListSaveBackupsRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!(await find.ExecuteAsync(request.ProfileName, cancellationToken)).TryGetValue(out var folder, out var error))
        {
            return Result.Failure<SavesPutBacks>(error);
        }

        var profile = folder.Profile.Name;
        var backups = await store.ListAsync(profile, cancellationToken);
        var there = Readable(backups);
        var undone = await journals.ListUndoneAsync(profile, cancellationToken);
        var changes = new List<SavesPutBackChange>();
        foreach (var before in backups.Where(b => b.Kind == SaveBackupKind.BeforePutBack && !undone.Contains(b.FileName)))
        {
            var from = await PutBackFromAsync(profile, before, cancellationToken);
            changes.Add(new SavesPutBackChange(before.FileName, before.CreatedAtUtc, SaveBackupNames.MadeAt(from), from is not null && there.Contains(from))
            {
                IsBackToBefore = from is not null && IsAnUndo(from),
            });
        }

        return Result.Success(await WithUnfinishedAsync(changes, folder.Unfinished, cancellationToken));

        // Put back by hand, the one it was taken before is still listed, so it says its time. A mark goes with its backup.
        bool IsAnUndo(string from) => SaveBackupNames.KindOf(from) == SaveBackupKind.BeforePutBack && (undone.Contains(from) || !there.Contains(from));
    }

    private static HashSet<string> Readable(IEnumerable<SaveBackup> backups) =>
        backups.Where(b => b.Saves is not null).Select(b => b.FileName).ToHashSet(StringComparer.OrdinalIgnoreCase);

    // Its backups are those of the profile that started it, which may be another one.
    private async Task<SavesPutBacks> WithUnfinishedAsync(List<SavesPutBackChange> changes, UnfinishedPutBack? unfinished, CancellationToken cancellationToken)
    {
        if (unfinished is null)
        {
            return new SavesPutBacks(changes, null);
        }

        var backups = await store.ListAsync(unfinished.ProfileName, cancellationToken);
        return new SavesPutBacks(changes, unfinished)
        {
            HasBothSets = unfinished.Journal is { } journal && Readable(backups).IsSupersetOf([journal.BackupFile, journal.BeforeFile]),
            NewestBefore = backups.FirstOrDefault(b => b.Kind == SaveBackupKind.BeforePutBack),
        };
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
