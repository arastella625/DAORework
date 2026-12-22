namespace DAORework.App.ViewModels;

/// <summary>
/// Every change to mods and fixes in one order, newest first (ADR-0066 §5): History's list, whose top is Home's
/// <i>Last change</i>, so the two always agree. Changes made at the same moment keep the order they're given in. Pure.
/// </summary>
public static class ChangeTimeline
{
    public static IReadOnlyList<(BackupRow Row, RecoverableChangesViewModel Where)> Of(params RecoverableChangesViewModel[] changes) =>
        [.. changes.SelectMany(where => where.Backups.Select(row => (row, where))).OrderByDescending(entry => entry.row.At)];
}
