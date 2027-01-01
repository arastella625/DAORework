using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Preferences;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods;
using DAORework.Core.Profiles;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// The first run (ADR-0066 §7, ADR-0072), one card at a time before the guide: <i>Welcome</i> while there's no profile,
/// then the Hall, whose lanterns light as the first check finds each part of the game, or the compass when it finds no
/// game yet. <i>Start the guide</i> ends it, and until then the Hall is kept, so a player who quits comes back to it.
/// </summary>
public sealed partial class FirstRunViewModel(GetPreferences getPreferences, SetHallOpen setHallOpen, ILogger<FirstRunViewModel> logger)
    : PageViewModel(logger)
{
    /// <summary>How long one lantern waits for the one before it, where motion is on.</summary>
    public static readonly TimeSpan Lighting = TimeSpan.FromSeconds(1.7);

    private IReadOnlyList<HallCheck>? _checks;
    private InstallsViewModel? _installs;
    private ProfileListViewModel? _profiles;
    private bool _hasProfile = true;
    private bool _inHall;
    private bool _noneRead;
    private bool _failed;
    private int _lighting;
    private Task _kept = Task.CompletedTask;

    /// <summary>Gets which card shows, if any.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Shows), nameof(InWelcome), nameof(InHall), nameof(NoGame), nameof(WaitsForGame))]
    public partial FirstRunStage Stage { get; private set; }

    /// <summary>Gets how many of the Hall's lanterns are lit.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Lights), nameof(HallTitle), nameof(HallSentence), nameof(HallButton), nameof(WaitsForGame))]
    public partial int Lit { get; private set; }

    public bool Shows => Stage != FirstRunStage.None;

    public bool InWelcome => Stage == FirstRunStage.Welcome;

    public bool InHall => Stage == FirstRunStage.Hall;

    public bool NoGame => Stage == FirstRunStage.NoGame;

    /// <summary>Gets a value indicating whether <i>Play</i> waits: until the Hall's first lantern is lit (ADR-0072 §6).</summary>
    public bool WaitsForGame => InWelcome || NoGame || (InHall && Lit == 0);

    /// <summary>Gets the Hall's checks, each lit or not yet.</summary>
    public IReadOnlyList<HallLight> Lights =>
        [.. (_checks ?? HallChecks.For([])).Select((check, i) => new HallLight(check.Name, i < Lit))];

    public string HallTitle => (Lit, Settled) switch
    {
        (3, _) => "All set",
        (_, true) => "Not ready yet",
        _ => "Finding your game",
    };

    public string HallSentence => (Lit, Settled) switch
    {
        (3, _) => "Everything DAORework needs is here.",
        (_, true) => "Something needs a look first. Troubleshooting says what.",
        _ => "It's checking your game. This takes a moment.",
    };

    /// <summary>Gets the Hall's one button, once the check is in: <i>Start the guide</i>, or <i>See what's wrong</i>.</summary>
    public string? HallButton => (Lit, Settled) switch
    {
        (3, _) => "Start the guide",
        (_, true) => "See what's wrong",
        _ => null,
    };

    /// <summary>Gets the looks <i>Welcome</i> offers: Settings' own, so a press keeps it.</summary>
    public LookListViewModel? Looks { get; private set; }

    /// <summary>Gets or sets whether the lanterns light one at a time, which the window knows: where pictures move and the look draws them.</summary>
    public Func<bool> LightsInTurn { get; set; } = () => false;

    /// <summary>Gets or sets how long it waits between lanterns; the tests don't.</summary>
    public Func<TimeSpan, CancellationToken, Task> WaitAsync { get; set; } = Task.Delay;

    /// <summary>Gets or sets where a button goes, set by Home.</summary>
    public Func<HomeTarget, CancellationToken, Task>? OpenAsync { get; set; }

    /// <summary>Gets or sets what <i>Start the guide</i> does after the Hall goes, set by Home.</summary>
    public Func<CancellationToken, Task>? StartGuideAsync { get; set; }

    /// <summary>Gets a value indicating whether the Hall is on <i>Not ready yet</i>, so what it waits for may be there by now.</summary>
    public bool WaitsForAFix => InHall && Settled && Lit < 3;

    // Every check is in and nothing more will light without another.
    private bool Settled => _checks is not null && Lit == HallChecks.Lit(_checks);

    /// <summary>
    /// Follows the profile list: <i>Welcome</i> shows once it has been read and holds none, so a returning player never
    /// sees it, and the first profile, made from <i>Find your game</i> or the header, opens the Hall (ADR-0072 §2).
    /// </summary>
    public void Watch(ProfileListViewModel profiles, InstallsViewModel installs, LookListViewModel looks)
    {
        ArgumentNullException.ThrowIfNull(profiles);
        (_installs, _profiles, Looks) = (installs, profiles, looks);
        _noneRead = profiles.HasNone;
        profiles.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ProfileListViewModel.HasNone))
            {
                var opens = _noneRead && !profiles.HasNone;
                _noneRead = profiles.HasNone;
                if (opens && !_inHall)
                {
                    _inHall = true;
                    _kept = KeepAsync(open: true);
                }

                Pick();
            }
        };
    }

    /// <summary>Reads whether the Hall was open when the window last closed. A preferences file that can't be read keeps it shut.</summary>
    public Task LoadAsync(CancellationToken cancellationToken = default) =>
        GuardAsync(
            async token =>
            {
                _inHall |= (await getPreferences.ExecuteAsync(new GetPreferencesRequest(), token)).TryGetValue(out var preferences, out _) && preferences.HallOpen;
                Pick();
            },
            cancellationToken);

    /// <summary>Follows Home: with no profile it's <i>Welcome</i>; with one, the Hall until it's left.</summary>
    public void Show(bool hasProfile)
    {
        _hasProfile = hasProfile;
        if (hasProfile && _inHall)
        {
            (_checks, _failed, Lit, _lighting) = (null, false, 0, _lighting + 1); // A new profile's check is to come.
            Changed();
        }

        Pick();
    }

    /// <summary>Lights the Hall from a check: null for one that couldn't run, which lights nothing.</summary>
    /// <returns>When the last lantern it lights is lit.</returns>
    public Task ShowReportAsync(IReadOnlyList<DiagnosticIssue>? issues)
    {
        if (!_inHall)
        {
            return Task.CompletedTask;
        }

        _failed = issues is null;
        _checks = issues is null ? [.. HallChecks.For([]).Select(check => check with { Passed = false })] : HallChecks.For(issues);
        Pick();
        Changed();
        return LightAsync(HallChecks.Lit(_checks));
    }

    private void Pick() => Stage = (_hasProfile, _inHall) switch
    {
        (false, _) when _noneRead => FirstRunStage.Welcome,
        (false, _) => FirstRunStage.None,
        (true, true) when _checks is { } checks && !checks[0].Passed && !_failed => FirstRunStage.NoGame,
        (true, true) => FirstRunStage.Hall,
        _ => FirstRunStage.None,
    };

    // One after another while motion is on (ADR-0072 §2); a later check that finds less puts them out at once. It isn't
    // cancelled: a later check, or another profile, stops it by moving the count on.
    private async Task LightAsync(int lit)
    {
        var lighting = ++_lighting;
        if (lit <= Lit || !LightsInTurn())
        {
            Lit = lit;
            return;
        }

        while (Lit < lit && lighting == _lighting)
        {
            await WaitAsync(Lighting, CancellationToken.None);
            if (lighting == _lighting)
            {
                Lit++;
            }
        }
    }

    // A file that can't be saved costs only the Hall after a restart, but the player hears so.
    private Task KeepAsync(bool open) =>
        GuardAsync(
            async token =>
            {
                if ((await setHallOpen.ExecuteAsync(open, token)).IsFailure)
                {
                    ReportFailure("DAORework couldn't save where you are, so after a restart it starts at Home.");
                }
            },
            CancellationToken.None);

    private void Changed()
    {
        OnPropertyChanged(nameof(Lights));
        OnPropertyChanged(nameof(HallTitle));
        OnPropertyChanged(nameof(HallSentence));
        OnPropertyChanged(nameof(HallButton));
    }

    /// <summary>
    /// Makes the first profile, named for the player as the mock's is (ADR-0072 §1), which looks for the game. Before the
    /// list is read the name might be taken, so it asks, as <i>New profile…</i> does.
    /// </summary>
    [RelayCommand]
    private Task FindYourGameAsync()
    {
        if (_profiles is not { } profiles)
        {
            return Task.CompletedTask;
        }

        if (!_noneRead)
        {
            profiles.NewProfileCommand.Execute(null);
            return Task.CompletedTask;
        }

        profiles.NewProfileName = ProfileName.Default.Value;
        return profiles.CreateProfileCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private async Task TakeHallButtonAsync(CancellationToken cancellationToken)
    {
        if (Lit < 3)
        {
            await (OpenAsync?.Invoke(HomeTarget.Diagnostics, cancellationToken) ?? Task.CompletedTask);
            return;
        }

        _inHall = false;
        Pick();
        await _kept; // One file, so the Hall's opening is saved before its closing.
        await (_kept = KeepAsync(open: false));
        await (StartGuideAsync?.Invoke(cancellationToken) ?? Task.CompletedTask);
    }

    [RelayCommand]
    private Task ChooseFolderAsync(CancellationToken cancellationToken) =>
        OpenAsync?.Invoke(HomeTarget.GameFolders, cancellationToken) ?? Task.CompletedTask;

    /// <summary>
    /// Looks on every drive again and uses the copy found, which checks the game again. With more than one, Game folders
    /// lets the player choose; what goes wrong is said here, not only there.
    /// </summary>
    [RelayCommand]
    private async Task LookAgainAsync(CancellationToken cancellationToken)
    {
        if (_installs is not { } installs)
        {
            return;
        }

        ReportStatus(string.Empty);
        await installs.DetectCommand.ExecuteAsync(null);
        if (installs.IsError)
        {
            ReportFailure(installs.StatusMessage);
        }
        else if (installs.Installs.Count > 1)
        {
            await (OpenAsync?.Invoke(HomeTarget.GameFolders, cancellationToken) ?? Task.CompletedTask);
        }
        else if (installs.Installs.FirstOrDefault() is { } found)
        {
            await installs.UseCommand.ExecuteAsync(found);
            if (installs.IsError)
            {
                ReportFailure(installs.StatusMessage);
            }
        }
        else
        {
            ReportStatus("Still no game found. Choose the folder, and DAORework will remember it.");
        }
    }
}
