namespace DAORework.App.ViewModels;

/// <summary>One row of cards on Mods.</summary>
/// <param name="Mods">Its mods, left to right.</param>
public sealed record ModCardRow(IReadOnlyList<LibraryModRow> Mods);
