using CommunityToolkit.Mvvm.ComponentModel;

namespace DAORework.App.ViewModels;

/// <summary>
/// One change in History (M6): what it did and when, which tab it's from, its barred door, and <i>Undo</i> on the
/// newest mod or fix and on saves put back, or <i>Undo to here</i> on an older one. It's lit while an undo it goes with is pointed at, and its
/// bar lifts once that undo is confirmed (ADR-0066 §5).
/// </summary>
/// <param name="change">The change, as its tab has it.</param>
/// <param name="when">The day it's under, and its time.</param>
public sealed partial class HistoryRow(HistoryChange change, (string Day, string Time) when) : ObservableObject
{
    public HistoryChange Change => change;

    public HistoryKind Kind => change.Kind;

    public string Day => when.Day;

    public string Time => when.Time;

    /// <summary>Gets what it did, such as <i>Turned on Blue Hair</i>.</summary>
    public string Text { get; } = change.Text;

    /// <summary>Gets a value indicating whether its button undoes it alone: the newest mod or fix, or any time saves were put back.</summary>
    public bool UndoesAlone => change.UndoesAlone;

    public bool CanUndo => change.CanUndo;

    /// <summary>Gets why it has no button, or null.</summary>
    public string? Note => change.Note;

    public string UndoText => UndoesAlone ? "Undo" : "Undo to here";

    /// <summary>Gets what's said under it: its time, after the tab it's from while the list has more than one, <i>Mods · 20:33</i>.</summary>
    public string Under => NamesKind ? $"{HistoryShowChoice.NameOf(Kind)} · {Time}" : Time;

    /// <summary>Gets or sets a value indicating whether it says which tab it's from, as the list shows more than one kind.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Under))]
    public partial bool NamesKind { get; set; }

    /// <summary>Gets or sets a value indicating whether it's the first shown under its day, with no thread from a change above.</summary>
    [ObservableProperty]
    public partial bool StartsDay { get; set; }

    /// <summary>Gets or sets a value indicating whether it's the last shown under its day, with no thread to a change below.</summary>
    [ObservableProperty]
    public partial bool EndsDay { get; set; }

    /// <summary>Gets or sets a value indicating whether an undo it goes with is pointed at.</summary>
    [ObservableProperty]
    public partial bool IsLit { get; set; }

    /// <summary>Gets or sets a value indicating whether its bar is lifting off, as it's about to be undone.</summary>
    [ObservableProperty]
    public partial bool IsLifting { get; set; }

    /// <summary>Says whether <paramref name="other"/> is the same change, said the same way.</summary>
    public bool SameAs(HistoryRow other) =>
        other is not null && Equals(change, other.Change) && Text == other.Text && Day == other.Day && Time == other.Time;
}
