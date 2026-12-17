namespace DAORework.App.ViewModels;

/// <summary>A mod in <i>Arrange</i>: its place in the order, and its row in the library for its picture (ADR-0066 §3).</summary>
/// <param name="Row">The mod's place in the order.</param>
/// <param name="Mod">The mod's row in the library, or null if the library hasn't caught up with the order yet.</param>
public sealed record ArrangeRow(LoadOrderRow Row, LibraryModRow? Mod)
{
    /// <summary>Gets the mod's name.</summary>
    public string Name => Row.Name;

    /// <summary>Gets what a screen reader says for <i>To top</i>, as every row has one.</summary>
    public string ToTopName => $"Move {Name} to the top";

    /// <summary>Gets what a screen reader says for <i>Up</i>.</summary>
    public string UpName => $"Move {Name} up";

    /// <summary>Gets what a screen reader says for <i>Down</i>.</summary>
    public string DownName => $"Move {Name} down";

    /// <summary>Gets what a screen reader says for <i>To bottom</i>.</summary>
    public string ToBottomName => $"Move {Name} to the bottom";
}
