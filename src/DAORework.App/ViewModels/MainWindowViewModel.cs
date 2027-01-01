using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DAORework.App.ViewModels;

/// <summary>The window: the profile selector and launch action in the header, and the pages below.</summary>
public sealed partial class MainWindowViewModel : ObservableObject
{
    /// <summary>The index of Home, the first tab (ADR-0026).</summary>
    public const int HomePage = 0;

    /// <summary>The index of the Mods tab.</summary>
    public const int ModsPage = 1;

    /// <summary>The index of the Fixes tab.</summary>
    public const int FixesPage = 2;

    /// <summary>The index of the Saves tab.</summary>
    public const int SavesPage = 3;

    /// <summary>The index of the History tab.</summary>
    public const int HistoryPage = 4;

    /// <summary>The index of the Settings tab, whose parts include the game folders and Troubleshooting.</summary>
    public const int SettingsPage = 5;

    private readonly GameRecheck _recheck;
    private Task? _initialization;
    private Task _selecting = Task.CompletedTask;
    private int _loadingProfiles;

    public MainWindowViewModel(ProfileListViewModel profiles, LaunchViewModel launch, PagesViewModel pages, SettingsPageViewModel settings, HomeViewModel home)
    {
        Profiles = profiles;
        Launch = launch;
        Launch.AfterPlayAsync = token => ModsTab.LastGame.RefreshAsync(token);
        Pages = pages;
        Settings = settings;
        Home = home;
        Launch.GameStarted += (_, _) =>
        {
            SelectedPage = HomePage; // Its card says so, once the doors have opened over the window (ADR-0066 §2).
            _ = Home.Moment.StartAsync();
        };
        _recheck = new GameRecheck(CheckTheGameAsync);
        Profiles.SelectionChanged += (_, name) => _selecting = SelectProfileAsync(name);
        Settings.Looks.ListChanged += (_, _) => _ = Pages.Profile.Look.RefreshAsync(); // A profile's own look can be one made a moment ago.
        Settings.Looks.ForProfile = Pages.Profile.Look;

        Diagnostics.AfterReportAsync = Home.ShowReportAsync;
        NextSteps.TakeStepAsync = TakeStepAsync;
        Home.Watch(ModsTab, Fixes, Saves.History);
        Home.First.Watch(Profiles, Profile.Installs, Settings.Looks);
        CheckAfterEachChange();
        ModsTab.Working.Watch(Diagnostics, "Checking your game", background: true);
        ModsTab.Working.Watch(Fixes.Change, "Working out the preview");
        ModsTab.Working.Watch(Saves, "Working on your saves");
        ModsTab.Working.Watch(Saves.PutBack, "Working out the preview");
        AfterTheCheck.Hold(GameCheckedAsync, Change, Fixes.Change, ModsTab.Programs);
        Home.PlayAsync = async _ =>
        {
            await Launch.LaunchCommand.ExecuteAsync(null);
            return Launch.ProfileName is not null && !Launch.IsError;
        };
        Home.NavigateAsync = OpenFromHomeAsync;
        ModsTab.NextMove.OpenAsync = OpenFromHomeAsync;
        ShareTheGameFolderRecord();
    }

    /// <summary>Gets or sets the tab shown; a next step switches to the tab its plan is on.</summary>
    [ObservableProperty]
    public partial int SelectedPage { get; set; }

    /// <summary>Gets the game's checks running in the background, done when the last one asked for has ended (ADR-0050 §1).</summary>
    public Task CheckingGame => _recheck.Running;

    /// <summary>Gets Home, the first tab (P2.5-25).</summary>
    public HomeViewModel Home { get; }

    /// <summary>Gets the suggested next steps, shown on Home (P2.5-07).</summary>
    public NextStepsViewModel NextSteps => Home.NextSteps;

    public ProfileListViewModel Profiles { get; }

    public LaunchViewModel Launch { get; }

    public PagesViewModel Pages { get; }

    public ProfilePageViewModel Profile => Pages.Profile;

    public DiagnosticsPageViewModel Diagnostics => Pages.Diagnostics;

    public ModsPageViewModel Mods => Pages.Mods;

    public HandInstalledViewModel HandInstalled => Pages.HandInstalled;

    public LibraryViewModel Library => Pages.Library;

    public ModsTabViewModel ModsTab => Pages.ModsTab;

    /// <summary>Gets the change running now, shown across the window, which locks until it ends (P2.6-22).</summary>
    public ChangeInProgress Change => ModsTab.Activation.Change;

    public FixesTabViewModel Fixes => Pages.Fixes;

    public SavesPageViewModel Saves => Pages.Saves;

    /// <summary>Gets the Settings page. It is about the app, not a profile, so it does not follow the selection.</summary>
    public SettingsPageViewModel Settings { get; }

    /// <summary>Loads the profile list and the custom looks once; the first profile becomes selected and the pages follow.</summary>
    public Task InitializeAsync(CancellationToken cancellationToken = default) =>
        _initialization ??= Task.WhenAll(LoadProfilesThenGuideAsync(cancellationToken), Settings.LoadAsync(cancellationToken), ModsTab.Layout.LoadAsync(cancellationToken), Home.Motion.LoadAsync(cancellationToken), Saves.Keep.LoadAsync(cancellationToken), ModsTab.ChargenAdds.Names.LoadAsync(cancellationToken));

    // The guide waits for the selected profile, so it opens on where the player is and never shows to one with mods on.
    private async Task LoadProfilesThenGuideAsync(CancellationToken cancellationToken)
    {
        await Home.First.LoadAsync(cancellationToken); // Before the profile's check, which lights the Hall if it's open.
        await Profiles.LoadAsync(cancellationToken);
        await _selecting;
        await Home.Guide.LoadAsync(cancellationToken);
    }

    /// <summary>Checks the game again in the background, once more if a check is running.</summary>
    public void CheckAgain() => _recheck.Request();

    /// <summary>Points the launch action and every page at <paramref name="profileName"/> (null clears them), then checks the game.</summary>
    public async Task SelectProfileAsync(string? profileName, CancellationToken cancellationToken = default)
    {
        Launch.ProfileName = profileName;
        Home.Show(profileName);
        _loadingProfiles++;
        try
        {
            await Pages.SelectProfileAsync(profileName, cancellationToken);
        }
        finally
        {
            if (--_loadingProfiles == 0)
            {
                Home.ShowLoaded(); // Not before the last one chosen: an earlier one's load can still be running.
            }
        }

        if (_loadingProfiles == 0 && Launch.ProfileName is not null)
        {
            _recheck.Request(); // In the background: Home says Checking your game until it's done (ADR-0050 §1).
        }
    }

    /// <summary>Leaving Home after finishing the guide: <i>You're set</i> has been said once (ADR-0051 §3).</summary>
    partial void OnSelectedPageChanged(int value)
    {
        if (value != HomePage)
        {
            Home.Guide.JustFinished = false;
        }
    }

    /// <summary>Shows the tab a step belongs on and opens its plan or list there; nothing is applied until the user applies it.</summary>
    private async Task TakeStepAsync(NextStepKind step, CancellationToken cancellationToken)
    {
        switch (step)
        {
            case NextStepKind.ApplyLargeAddressAware:
                SelectedPage = FixesPage;
                await Fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);
                break;
            case NextStepKind.InstallDxvk:
                SelectedPage = FixesPage;
                Fixes.Change.InstallDxvkCommand.Execute(null);
                break;
            case NextStepKind.ChooseGameDocumentsFolder:
                await OpenFromHomeAsync(HomeTarget.GameFolders, cancellationToken);
                break;
            case NextStepKind.SeeNewDownloads:
                await OpenFromHomeAsync(HomeTarget.ModsLibrary, cancellationToken);
                await ModsTab.AddMods.OpenCommand.ExecuteAsync(null);
                break;
            case NextStepKind.FindProblemMod:
                SelectedPage = FixesPage;
                Fixes.Trouble?.AskCommand.Execute(null);
                break;
            default:
                SelectedPage = ModsPage;
                await ModsTab.Handover.RefreshAsync(cancellationToken);
                break;
        }
    }

    // A Home button: the tab and section it names.
    private Task OpenFromHomeAsync(HomeTarget target, CancellationToken cancellationToken)
    {
        switch (target)
        {
            case HomeTarget.Diagnostics:
                SelectedPage = SettingsPage;
                Settings.Part = SettingsPart.Troubleshooting;
                break;
            case HomeTarget.GameFolders:
                SelectedPage = SettingsPage;
                Settings.Part = SettingsPart.GameFolders;
                break;
            case HomeTarget.Fixes:
                SelectedPage = FixesPage;
                break;
            case HomeTarget.History:
                SelectedPage = HistoryPage;
                break;
            default:
                SelectedPage = ModsPage;
                ShowOnModsPage(target);
                break;
        }

        return Task.CompletedTask;
    }

    // Every change to mods or fixes records a backup, so a new one means the game is checked again, as does a new game
    // folder. Loading a profile fills the same lists, and is checked once when it's done instead.
    private void CheckAfterEachChange()
    {
        void Changed()
        {
            if (_loadingProfiles == 0 && Diagnostics.ProfileName is not null)
            {
                Home.ShowChecking();
                _recheck.Request();
            }
        }

        NotifyCollectionChangedEventHandler backups = (_, _) => Changed();
        ModsTab.Changes.Backups.CollectionChanged += backups;
        Fixes.Status.Backups.CollectionChanged += backups;
        Profile.Paths.AfterSave = () =>
        {
            Changed();
            _ = Fixes.Status.RefreshAsync(); // The fixes' cards are of the game folder now named.
        };
        Profile.Installs.Applied += (_, _) => Changed();
    }

    // The check running now, whether in the background or started from Troubleshooting. WhenAny: one that failed has still ended.
    private Task GameCheckedAsync() =>
        Task.WhenAny(Task.WhenAll(CheckingGame, Diagnostics.RunDiagnosticsCommand.ExecutionTask ?? Task.CompletedTask));

    // Waits for a check started from Troubleshooting first, so two never run at once. A check for a profile no longer
    // chosen ends quietly: the new profile's own check follows.
    private async Task CheckTheGameAsync()
    {
        if (Diagnostics.RunDiagnosticsCommand.ExecutionTask is { IsCompleted: false } running)
        {
            await running;
        }

        var profileName = Diagnostics.ProfileName;
        Home.ShowChecking();
        await Diagnostics.RunDiagnosticsCommand.ExecuteAsync(null);
        if (profileName == Diagnostics.ProfileName)
        {
            Home.ShowCheckEnded();
        }
    }

    /// <summary>
    /// Mods that run inside the game share the game folder's record with the fixes (ADR-0033 §4), so History's fix list
    /// shows a change made on the Mods tab, and the Mods tab shows what an undo there put back.
    /// </summary>
    private void ShareTheGameFolderRecord()
    {
        var programs = ModsTab.Programs;
        var afterProgram = programs.AfterChangeAsync;
        programs.AfterChangeAsync = async token =>
        {
            if (afterProgram is not null)
            {
                await afterProgram(token);
            }

            await Fixes.Status.RefreshAsync(token);
        };
        Fixes.Status.AfterChangeAsync = programs.RefreshActiveAsync;
        Fixes.Watch(programs);
        Fixes.Status.ModName = id => ModsTab.Changes.NameOf(id);
        Fixes.Trouble = new TroubleViewModel(ModsTab.ProblemSearch, ModsTab.LastGame, ModsTab.Library.Mods);
    }

    // Home's cards open the Mods page as they say: Arrange for an overlap, or every mod.
    private void ShowOnModsPage(HomeTarget target)
    {
        ModsTab.Library.About.CloseCommand.Execute(null); // A mod's sheet is over the list, so what Home opens would stay hidden.
        var filter = ModsTab.Filter;
        filter.Kind = ModKindFilter.All;
        filter.Show = ModShowFilter.All;
        filter.Arranging = target == HomeTarget.ModsArrange;
        filter.NoteOpenedFromHome();
    }
}
