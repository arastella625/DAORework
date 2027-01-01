namespace DAORework.App.ViewModels;

/// <summary>
/// Every change to mods, fixes and saves in one order, newest first (ADR-0066 §5): History's list, whose top is Home's
/// <i>Last change</i>, so the two always agree. Changes made at the same moment keep the order they're given in. Pure.
/// </summary>
public static class ChangeTimeline
{
    public static IReadOnlyList<HistoryChange> Of(RecoverableChangesViewModel mods, RecoverableChangesViewModel fixes, SavesHistoryViewModel saves)
    {
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(fixes);
        ArgumentNullException.ThrowIfNull(saves);
        IEnumerable<HistoryChange> all =
        [
            .. mods.Backups.Select(row => new FilesChange(row, mods, HistoryKind.Mods)),
            .. fixes.Backups.Select(row => new FilesChange(row, fixes, HistoryKind.Fixes)),
            .. saves.Changes.Select(row => new SavesChange(row, saves)),
        ];
        return [.. all.OrderByDescending(change => change.At)];
    }
}
