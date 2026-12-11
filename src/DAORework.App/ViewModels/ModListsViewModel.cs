namespace DAORework.App.ViewModels;

/// <summary>
/// The Mods tab's two lists of mods, the Library and what is found in the game, which both read the Library, and the
/// refreshes that reach them, one at a time and each with one reading of it (ADR-0059, ADR-0061). Grouped so the tab
/// stays within five dependencies (ENGINEERING_STANDARDS §3).
/// </summary>
public sealed class ModListsViewModel(LibraryViewModel library, HandInstalledViewModel handInstalled, PanelRefreshes refreshes)
{
    public LibraryViewModel Library { get; } = library;

    public HandInstalledViewModel HandInstalled { get; } = handInstalled;

    /// <summary>Gets the tab's refreshes, so the panels they reach read the Library once between them.</summary>
    public PanelRefreshes Refreshes { get; } = refreshes;
}
