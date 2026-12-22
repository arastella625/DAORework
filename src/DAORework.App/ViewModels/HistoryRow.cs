using CommunityToolkit.Mvvm.ComponentModel;

namespace DAORework.App.ViewModels;

/// <summary>
/// One change in History (M6): what it did and when, which tab it's from, its barred door, and <i>Undo</i> on the
/// newest of its kind or <i>Undo to here</i> on an older one. It's lit while an undo it goes with is pointed at, and its
/// bar lifts once that undo is confirmed (ADR-0066 §5).
/// </summary>
/// <param name="backup">The change, as the Mods or Fixes tab has it.</param>
/// <param name="kind">What it was made to.</param>
/// <param name="where">The changes it's one of, which undo it.</param>
/// <param name="when">The day it's under, and its time.</param>
public sealed partial class HistoryRow(BackupRow backup, HistoryKind kind, RecoverableChangesViewModel where, (string Day, string Time) when) : ObservableObject
{
    public BackupRow Backup => backup;

    public HistoryKind Kind => kind;

    public RecoverableChangesViewModel Where => where;

    public string Day => when.Day;

    public string Time => when.Time;

    /// <summary>Gets what it did, such as <i>Turned on Blue Hair</i>.</summary>
    public string Text => backup.Change ?? "A change";

    /// <summary>Gets a value indicating whether it's the newest change of its kind, so its button undoes it alone.</summary>
    public bool IsNewest => where.Backups.Count > 0 && Equals(where.Backups[0], backup);

    public string UndoText => IsNewest ? "Undo" : "Undo to here";

    /// <summary>Gets what's said under it: its time, after the tab it's from while the list has more than one, <i>Mods · 20:33</i>.</summary>
    public string Under => NamesKind ? $"{HistoryShowChoice.NameOf(kind)} · {Time}" : Time;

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
        other is not null && Equals(backup, other.Backup) && kind == other.Kind && Day == other.Day && Time == other.Time;
}
