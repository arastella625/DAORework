namespace DAORework.App.ViewModels;

/// <summary>One line of <i>Show</i> on History: <i>Everything</i>, or one kind of change alone.</summary>
/// <param name="Label">What the list says.</param>
/// <param name="Kind">The kind it shows, or null for every kind.</param>
public sealed record HistoryShowChoice(string Label, HistoryKind? Kind)
{
    /// <summary>Gets every choice, <i>Everything</i> first.</summary>
    public static IReadOnlyList<HistoryShowChoice> All { get; } =
        [new("Everything", null), new("Mods", HistoryKind.Mods), new("Fixes", HistoryKind.Fixes)];

    public bool Shows(HistoryKind kind) => Kind is null || Kind == kind;

    /// <summary>What a screen reader says of it in the list.</summary>
    public override string ToString() => Label;
}
