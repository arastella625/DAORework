using DAORework.Application.Abstractions;

namespace DAORework.App.ViewModels;

/// <summary>
/// The Mods tab's two lists of mods, the Library and what is found in the game, which both read the Library, and one
/// reading of it for a refresh (ADR-0059). Grouped so the tab stays within five dependencies (ENGINEERING_STANDARDS §3).
/// </summary>
public sealed class ModListsViewModel(LibraryViewModel library, HandInstalledViewModel handInstalled, ILibraryReading reading)
{
    public LibraryViewModel Library { get; } = library;

    public HandInstalledViewModel HandInstalled { get; } = handInstalled;

    /// <summary>Gets the reading a refresh opens, so the panels it reaches read the Library once between them.</summary>
    public ILibraryReading Reading { get; } = reading;
}
