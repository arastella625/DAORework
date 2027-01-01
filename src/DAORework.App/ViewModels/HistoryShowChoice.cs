using CommunityToolkit.Mvvm.ComponentModel;

namespace DAORework.App.ViewModels;

/// <summary>
/// One line of <i>Show</i> on History, counted as on Mods: <i>Everything (3)</i>, or one kind alone, <i>Fixes (1)</i>.
/// Each kind is named as its tab is.
/// </summary>
/// <param name="kind">The kind it shows, or null for every kind.</param>
public sealed partial class HistoryShowChoice(HistoryKind? kind) : ObservableObject
{
    public HistoryKind? Kind => kind;

    [ObservableProperty]
    public partial string Label { get; private set; } = NameOf(kind);

    /// <summary>Gets a new set of choices: <i>Everything</i> first, then each kind in the order of the tabs.</summary>
    public static IReadOnlyList<HistoryShowChoice> Each() => [new(null), new(HistoryKind.Mods), new(HistoryKind.Fixes), new(HistoryKind.Saves)];

    /// <summary>Gets a kind's name, as its tab has it, or <i>Everything</i> for null.</summary>
    public static string NameOf(HistoryKind? kind) => kind switch
    {
        HistoryKind.Mods => "Mods",
        HistoryKind.Fixes => "Fixes",
        HistoryKind.Saves => "Saves",
        _ => "Everything",
    };

    public bool Shows(HistoryKind other) => kind is null || kind == other;

    public void Count(int changes) => Label = $"{NameOf(kind)} ({changes})";

    /// <summary>What a screen reader says of it in the list.</summary>
    public override string ToString() => Label;
}
