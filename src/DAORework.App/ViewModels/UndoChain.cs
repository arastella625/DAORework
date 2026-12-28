namespace DAORework.App.ViewModels;

/// <summary>
/// The changes an undo back to before one takes, newest first: it, and every one made to the same folder since
/// (P2.11-11, <see cref="Application.Mods.Changes.UndoChangesTo"/>). History lights them, and the sheet names them. Pure.
/// </summary>
public static class UndoChain
{
    /// <param name="newestFirst">The folder's changes, as History shows them.</param>
    /// <param name="backup">The change to undo back to before.</param>
    public static IReadOnlyList<BackupRow> Of(IReadOnlyList<BackupRow> newestFirst, BackupRow backup)
    {
        ArgumentNullException.ThrowIfNull(newestFirst);
        var at = newestFirst.ToList().IndexOf(backup);
        return at < 0 ? [backup] : [.. newestFirst.Take(at + 1)];
    }
}
