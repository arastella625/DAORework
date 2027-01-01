using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Preferences;
using DAORework.Core.Mods;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// The cozy guide (ADR-0051, P2.9-03), done by hand (ADR-0066 §7, ADR-0072 §4): Home's one card while it runs, a step at
/// a time, each with its picture and one button that does the step there or goes where it's done. It opens at the first
/// step not done, and goes on by itself to the next one not done as the step it shows is done, on any page; a lantern
/// or <i>Next</i> moves it too. The first mod's book is seen on the bookcase before it goes on. Skipping or finishing it is remembered; Settings brings it back.
/// </summary>
public sealed partial class CozyGuideViewModel : PageViewModel
{
    /// <summary>How long <i>Add mods</i> stays once the first mod is on the bookcase: as long as a lantern in the Hall takes to light.</summary>
    public static readonly TimeSpan Landing = FirstRunViewModel.Lighting;

    private readonly GetPreferences _getPreferences;
    private readonly SetGuideClosed _setGuideClosed;
    private NextMoveFacts? _facts;
    private bool _loaded;
    private bool _closed;
    private bool _seen;
    private int _shown;
    private bool? _forProfile;
    private bool _again;
    private int _landing;

    public CozyGuideViewModel(GetPreferences getPreferences, SetGuideClosed setGuideClosed, ILogger<CozyGuideViewModel> logger)
        : base(logger)
    {
        (_getPreferences, _setGuideClosed) = (getPreferences, setGuideClosed);
        Downloads.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(GuideDownloadsViewModel.Any))
            {
                OnPropertyChanged(nameof(ListsDownloads));
            }
        };
    }

    /// <summary>Gets or sets how a place is opened, set by Home.</summary>
    public Func<HomeTarget, CancellationToken, Task>? OpenAsync { get; set; }

    /// <summary>Gets or sets how mods already in the game are taken over, set by Home: as its next step does.</summary>
    public Func<CancellationToken, Task>? TakeOverAsync { get; set; }

    /// <summary>Gets or sets how the game is started, set by Home; true when it started.</summary>
    public Func<CancellationToken, Task<bool>>? PlayAsync { get; set; }

    /// <summary>Gets or sets how long it waits for a book to be seen; the tests don't.</summary>
    public Func<TimeSpan, CancellationToken, Task> WaitAsync { get; set; } = Task.Delay;

    /// <summary>Gets the four steps, each marked done or not.</summary>
    public ObservableCollection<GuideStep> Steps { get; } = [];

    /// <summary>Gets the four lanterns along the card's foot, one a step.</summary>
    public IReadOnlyList<GuideLantern> Lanterns { get; } =
        [new(0, "Find your game"), new(1, "Add mods"), new(2, "Turn them on"), new(3, "Play")];

    /// <summary>Gets the bookcase that <i>Add mods</i> and <i>Turn them on</i> show.</summary>
    public GuideShelfViewModel Shelf { get; } = new();

    /// <summary>Gets the downloads <i>Add mods</i> lists as cards.</summary>
    public GuideDownloadsViewModel Downloads { get; } = new();

    /// <summary>Gets the step shown.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsFind), nameof(ShowsAdd), nameof(ListsDownloads), nameof(ShowsSwitch), nameof(ShowsPlay), nameof(TakesOver), nameof(StepOf), nameof(NextLabel), nameof(IsDone))]
    public partial GuideStep? Current { get; private set; }

    [ObservableProperty]
    public partial bool IsShown { get; private set; }

    /// <summary>Gets or sets a value indicating whether the guide was finished in this session, so Home says so once.</summary>
    [ObservableProperty]
    public partial bool JustFinished { get; set; }

    public bool ShowsFind => Current?.Kind == GuideStepKind.FindYourGame;

    public bool ShowsAdd => Current?.Kind == GuideStepKind.AddMods;

    /// <summary>Gets a value indicating whether <i>Add mods</i> lists the new downloads as cards, in place of its button.</summary>
    public bool ListsDownloads => ShowsAdd && Downloads.Any;

    public bool ShowsSwitch => Current?.Kind == GuideStepKind.TurnThemOn;

    public bool ShowsPlay => Current?.Kind == GuideStepKind.Play;

    /// <summary>Gets a value indicating whether <i>Turn them on</i> takes over the mods in the game, the Library having none.</summary>
    public bool TakesOver => ShowsSwitch && _facts is { } facts && CozyGuide.TakesOver(facts);

    /// <summary>Gets a value indicating whether the step shown is done, which makes <i>Next</i> its main button.</summary>
    public bool IsDone => Current?.IsDone == true;

    public string StepOf => $"Step {_shown + 1} of {Lanterns.Count}";

    /// <summary>Gets the button to the next step: <i>Next</i> once this one's done, <i>Not now</i> before.</summary>
    public string NextLabel => IsDone ? "Next" : "Not now";

    /// <summary>Reads whether the guide was closed. A preferences file that can't be read shows the guide.</summary>
    public Task LoadAsync(CancellationToken cancellationToken = default) =>
        GuardAsync(
            async token =>
            {
                _closed = (await _getPreferences.ExecuteAsync(new GetPreferencesRequest(), token)).TryGetValue(out var preferences, out _) && preferences.GuideClosed;
                _loaded = true;
                Show();
            },
            cancellationToken);

    /// <summary>Follows where the player is: a step done anywhere in the window shows as done here.</summary>
    public void Follow(NextMoveFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        _facts = facts;
        Show();
    }

    /// <summary>Each step's button does it here or goes where it's done (ADR-0072 §4); <i>Play</i> finishes the guide once the game starts.</summary>
    [RelayCommand]
    private async Task TakeStepAsync(CancellationToken cancellationToken)
    {
        switch (Current?.Kind)
        {
            case GuideStepKind.Play when PlayAsync is { } play && await play(cancellationToken):
                await CloseAsync(finished: true, cancellationToken);
                break;
            case GuideStepKind.FindYourGame:
                await OpenTargetAsync(HomeTarget.GameFolders, cancellationToken);
                break;
            case GuideStepKind.AddMods:
                await Shelf.AddModsCommand.ExecuteAsync(null);
                break;
            case GuideStepKind.TurnThemOn:
                await TurnThemOnAsync(cancellationToken);
                break;
            default:
                break;
        }
    }

    /// <summary>A lantern goes to its step.</summary>
    [RelayCommand]
    private void GoTo(GuideLantern lantern)
    {
        _landing++; // The player's own choice, which a wait for a book doesn't move.
        _shown = lantern.Index;
        Show();
    }

    /// <summary><i>See them all on Mods</i>: the mods <i>Turn them on</i> hasn't room for.</summary>
    [RelayCommand]
    private Task SeeThemAllAsync(CancellationToken cancellationToken) => OpenTargetAsync(HomeTarget.ModsLibrary, cancellationToken);

    [RelayCommand]
    private void Next()
    {
        _landing++;
        _shown = Math.Min(_shown + 1, Lanterns.Count - 1);
        Show();
    }

    // To Mods, where the switches are, or, with mods only in the game, taking them over, which shows its preview first.
    private Task TurnThemOnAsync(CancellationToken cancellationToken) =>
        TakesOver && TakeOverAsync is { } takeOver ? takeOver(cancellationToken) : OpenTargetAsync(HomeTarget.ModsLibrary, cancellationToken);

    private Task OpenTargetAsync(HomeTarget target, CancellationToken cancellationToken) =>
        OpenAsync?.Invoke(target, cancellationToken) ?? Task.CompletedTask;

    [RelayCommand]
    private Task SkipAsync(CancellationToken cancellationToken) => CloseAsync(finished: false, cancellationToken);

    /// <summary>Settings › <i>Show the guide again</i>, or the Hall's <i>Start the guide</i>: back at the first step not done.</summary>
    [RelayCommand]
    private Task ShowAgainAsync(CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                await _setGuideClosed.ExecuteAsync(closed: false, token);
                _closed = false;
                (_seen, _again) = (true, true);
                JustFinished = false;
                Show();
                ReportSuccess("The guide is back on Home.");
            },
            cancellationToken);

    private Task CloseAsync(bool finished, CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                await _setGuideClosed.ExecuteAsync(closed: true, token);
                _closed = true;
                JustFinished = finished;
                Show();
            },
            cancellationToken);

    // Nothing shows until both the choice to close it and where the player is are known, so it never flashes up.
    private void Show()
    {
        var facts = _facts ?? new NextMoveFacts(false, false, false, 0, 0, 0);
        var steps = CozyGuide.For(facts);
        var watched = IsShown;
        IsShown = _loaded && _facts is not null && CozyGuide.Shows(_closed, facts, _seen);
        _seen |= IsShown;
        var fresh = IsShown && (!watched || _again || _forProfile != facts.HasProfile); // Shown again, asked for again, or for a new profile.
        (_forProfile, _again) = (facts.HasProfile, false);
        var lands = MoveOn(steps, facts, fresh, watched);
        Steps.Clear();
        foreach (var step in steps)
        {
            Steps.Add(step);
        }

        Light(steps, watched && IsShown);
        Current = steps[_shown];
        if (lands)
        {
            _ = GoOnOnceSeenAsync(++_landing);
        }
    }

    // Whether the step shown was done since, here or on another page, which takes the guide on (ADR-0072 §4).
    private bool DoneJustNow(IReadOnlyList<GuideStep> steps, bool watched) =>
        watched && Current is { IsDone: false } shown && shown.Kind == steps[_shown].Kind && steps[_shown].IsDone;

    // Picks the step to show. True when it stays for the first mod's book to be seen; mods found in the game have none.
    private bool MoveOn(IReadOnlyList<GuideStep> steps, NextMoveFacts facts, bool fresh, bool watched)
    {
        if (fresh)
        {
            _landing++;
            _shown = CozyGuide.Current(steps);
            return false;
        }

        var done = DoneJustNow(steps, watched);
        var lands = done && steps[_shown].Kind == GuideStepKind.AddMods && facts.InLibrary > 0;
        _shown = done && !lands ? CozyGuide.After(steps, _shown) : _shown;
        return lands;
    }

    // It isn't cancelled: a lantern, Next or the guide shown afresh stops it by moving the count on, and a mod taken out again leaves the step not done.
    private async Task GoOnOnceSeenAsync(int landing)
    {
        await WaitAsync(Landing, CancellationToken.None);
        if (landing == _landing && IsShown && Current is { Kind: GuideStepKind.AddMods, IsDone: true })
        {
            _shown = CozyGuide.After(Steps, _shown);
            Show();
        }
    }

    // A step done while the guide shows lights its lantern; the one lit last is the one that burns (ADR-0057 §2).
    private void Light(IReadOnlyList<GuideStep> steps, bool watched)
    {
        var lit = Lanterns.Where(lantern => watched && !lantern.IsDone && steps[lantern.Index].IsDone).ToList();
        foreach (var lantern in Lanterns)
        {
            if (lit.Count > 0 && !lit.Contains(lantern))
            {
                lantern.Rest();
            }

            lantern.Show(steps[lantern.Index], lantern.Index == _shown, watched);
        }
    }
}
