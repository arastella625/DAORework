namespace DAORework.App.ViewModels;

/// <summary>
/// What is said of <i>Undo to here</i> when it takes more than one change (ADR-0066 §5, M6): the sheet names each one,
/// newest first, and says what it leaves alone; once it's done, History says how many went. Pure.
/// </summary>
public static class UndoWords
{
    /// <summary>The sheet's title for <paramref name="changes"/> changes, of which there are two or more.</summary>
    public static string Title(int changes) => $"Undo {changes} changes";

    /// <summary>Each change by what it did, newest first, one a line, then what doesn't change.</summary>
    /// <param name="newestFirst">The changes the undo takes.</param>
    /// <param name="othersStay">What it leaves alone, as the changes of its kind say it.</param>
    public static string Each(IEnumerable<BackupRow> newestFirst, string othersStay) =>
        string.Join('\n', newestFirst.Select(row => $"Undoes \u201c{row.Change ?? "a change"}\u201d.").Append(othersStay));

    /// <summary>What History says once it's done, such as <i>Undone: Turned on Blue Hair</i> or <i>Undid 3 changes</i>.</summary>
    public static string Done(ChangeUndoneEventArgs undone)
    {
        ArgumentNullException.ThrowIfNull(undone);
        return undone.Count == 1 ? $"Undone: {undone.Change ?? "the change that stopped"}." : $"Undid {undone.Count} changes.";
    }
}
