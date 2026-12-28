namespace DAORework.App.ViewModels;

/// <summary>The tab pages, grouped so the window stays within five dependencies (ENGINEERING_STANDARDS §3).</summary>
public sealed class PagesViewModel
{
    private int _picked; // One more for each profile picked, so an older pick stops before its next page.

    public PagesViewModel(
        ProfilePageViewModel profile,
        DiagnosticsPageViewModel diagnostics,
        ModsTabViewModel modsTab,
        SavesPageViewModel saves,
        FixesTabViewModel fixes)
    {
        Profile = profile;
        Diagnostics = diagnostics;
        ModsTab = modsTab;
        Saves = saves;
        Fixes = fixes;
    }

    public ProfilePageViewModel Profile { get; }

    public DiagnosticsPageViewModel Diagnostics { get; }

    /// <summary>Gets the Mods tab's panels.</summary>
    public ModsTabViewModel ModsTab { get; }

    public ModsPageViewModel Mods => ModsTab.Folders;

    /// <summary>Gets the Mods tab's <i>Installed by hand</i> list (P2.5-02).</summary>
    public HandInstalledViewModel HandInstalled => ModsTab.HandInstalled;

    /// <summary>Gets the Mods tab's <i>Library</i> (P3-04).</summary>
    public LibraryViewModel Library => ModsTab.Library;

    public SavesPageViewModel Saves { get; }

    /// <summary>Gets the Fixes tab (P2.5-06).</summary>
    public FixesTabViewModel Fixes { get; }

    /// <summary>Points every page at <paramref name="profileName"/> (null clears them).</summary>
    public async Task SelectProfileAsync(string? profileName, CancellationToken cancellationToken = default)
    {
        var picked = ++_picked;
        Diagnostics.Load(profileName);
        Fixes.Switches.Forget(profileName); // Read last, as its changes are named by the mods.
        var saves = Saves.LoadAsync(profileName, cancellationToken); // Beside the mods, whose files can take minutes to read: Saves said to choose a profile until then.
        await ModsTab.SelectProfileAsync(profileName, cancellationToken);
        if (picked == _picked)
        {
            await Profile.LoadAsync(profileName, cancellationToken);
        }

        await saves;
        if (picked == _picked)
        {
            // Asked again: another can be picked while the saves are read, and a fix would go on this one's game.
            await Fixes.SelectProfileAsync(profileName, cancellationToken);
        }
    }
}
