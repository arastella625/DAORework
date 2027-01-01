namespace DAORework.App.ViewModels;

/// <summary>A mod in <i>Arrange</i>: its place in the order, and its row in the library for its picture (ADR-0066 §3).</summary>
/// <param name="Row">The mod's place in the order.</param>
/// <param name="Mod">The mod's row in the library, or null if the library hasn't caught up with the order yet.</param>
public sealed record ArrangeRow(LoadOrderRow Row, LibraryModRow? Mod)
{
    /// <summary>Gets the mod's name.</summary>
    public string Name => Row.Name;
}
