using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods;

namespace DAORework.App.ViewModels;

/// <summary>
/// Home, the first tab (ADR-0026, P2.5-25): one card with a headline, a sentence and a button (ADR-0050 §1), or what it
/// says for a moment (ADR-0066 §2), the last change with <i>Undo</i>, and at most three suggestions. It shows what the other tabs know; their buttons take the user there.
/// </summary>
public sealed partial class HomeViewModel : ObservableObject
{
    private GameCheck? _check;
    private bool _hasProfile;
    private bool _isLoading;

    public HomeViewModel(NextStepsViewModel nextSteps, CozyGuideViewModel guide, MotionViewModel motion, FirstRunViewModel first, HistoryViewModel history)
    {
        First = first;
        History = history;
        NextSteps = nextSteps;
        WorthALook = new WorthALookViewModel(nextSteps);
        Guide = guide;
        Motion = motion;
        Guide.OpenAsync = OpenAsync;
        Guide.PlayAsync = token => PlayAsync?.Invoke(token) ?? Task.FromResult(false);
        First.OpenAsync = OpenAsync;
        First.StartGuideAsync = _ => Guide.ShowAgainCommand.ExecuteAsync(null); // At the first step not done by now.
        First.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(FirstRunViewModel.Stage))
            {
                OnPropertyChanged(nameof(ShowsFirst));
                ShowsChanged();
            }
        };
        Moment.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(HomeMomentViewModel.Card))
            {
                ShowCard();
            }
        };
        Guide.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(CozyGuideViewModel.IsShown))
            {
                ShowsChanged();
            }
        };
        Show(profileName: null);
    }

    /// <summary>Gets the first run's cards: <i>Welcome</i>, the Hall and the compass (ADR-0072).</summary>
    public FirstRunViewModel First { get; }

    /// <summary>Gets the cozy guide, Home's card while it runs (ADR-0051).</summary>
    public CozyGuideViewModel Guide { get; }

    /// <summary>Gets whether the window's pictures move, such as the headline's mark (ADR-0057). Settings shows the choice.</summary>
    public MotionViewModel Motion { get; }

    /// <summary>Gets what Home says for a moment: while a change is made, once it's in, and as the game starts.</summary>
    public HomeMomentViewModel Moment { get; } = new();

    /// <summary>Gets <i>Last change</i>, with <i>Undo</i>.</summary>
    public LastChangeViewModel Last { get; } = new();

    /// <summary>Gets History (P2.11-11), whose top is <see cref="Last"/>: Home follows both, so they agree.</summary>
    public HistoryViewModel History { get; }

    /// <summary>Gets a value indicating whether the guide takes the card's place: not while the game can't start, a change is unfinished, or Home says something for a moment.</summary>
    public bool ShowsGuide => !ShowsFirst && Guide.IsShown && Moment.Card is null && Card.Kind is not (HomeHeadlineKind.NotReady or HomeHeadlineKind.ChangeStopped);

    /// <summary>Gets a value indicating whether a first-run card takes the card's place: not for a moment, nor while a change is stopped.</summary>
    public bool ShowsFirst => First.Shows && Moment.Card is null && Card.Kind != HomeHeadlineKind.ChangeStopped;

    /// <summary>Gets a value indicating whether the headline shows: neither the first run nor the guide does.</summary>
    public bool ShowsHeadline => !ShowsFirst && !ShowsGuide;

    /// <summary>
    /// Gets a value indicating whether the headline's mark may play its clip (ADR-0057): not behind the guide, nor while
    /// a profile loads.
    /// </summary>
    public bool MarkMoves => ShowsHeadline && !_isLoading;

    /// <summary>Gets the steps from the last check of the game (P2.5-07); <see cref="WorthALook"/> shows them first.</summary>
    public NextStepsViewModel NextSteps { get; }

    /// <summary>Gets <i>Worth a look</i>: the check's steps, new downloads and <i>Find the problem mod</i>, at most three.</summary>
    public WorthALookViewModel WorthALook { get; }

    /// <summary>Gets the readiness strip, once <see cref="Watch"/> has given it the Mods tab; Home reads whether a mod is on from it.</summary>
    [ObservableProperty]
    public partial SetupSummary? Setup { get; private set; }

    /// <summary>Gets the one next step, once <see cref="Watch"/> has given it the Mods tab (P2.6-27); the card says it.</summary>
    [ObservableProperty]
    public partial NextMoveCard? NextMove { get; private set; }

    /// <summary>Gets the question about watching the downloads folder, once <see cref="Watch"/> has given it the Mods tab.</summary>
    [ObservableProperty]
    public partial NewDownloadsViewModel? NewDownloads { get; private set; }

    /// <summary>Gets or sets what a Home button does, set by the window: switch to a tab and open the right part.</summary>
    public Func<HomeTarget, CancellationToken, Task>? NavigateAsync { get; set; }

    /// <summary>Gets or sets how the game is started, set by the window: the header's <i>Play</i>; true when it started.</summary>
    public Func<CancellationToken, Task<bool>>? PlayAsync { get; set; }

    /// <summary>Gets Home's one card: its headline, sentence and button (P2.10-02).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasButton), nameof(IsChecking), nameof(ShowsFirstSteps), nameof(ShowsGuide), nameof(ShowsFirst), nameof(ShowsHeadline), nameof(MarkMoves))]
    public partial HomeHeadline Card { get; private set; } = HomeHeadlines.For(NextMoves.For(new NextMoveFacts(false, false, false, 0, 0, 0)), null, 0);

    public bool HasButton => Card.Button is not null;

    /// <summary>Gets a value indicating whether the way to a first game may show: not for a moment, nor while a change is stopped.</summary>
    public bool ShowsFirstSteps => !_isLoading && Moment.Card is null && Card.Kind != HomeHeadlineKind.ChangeStopped;

    public bool IsChecking => Card.Kind == HomeHeadlineKind.Checking;

    /// <summary>Follows the Mods and Fixes tabs and the saves put back, so the readiness strip and the last change stay current.</summary>
    public void Watch(ModsTabViewModel mods, FixesTabViewModel fixes, SavesHistoryViewModel saves)
    {
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(fixes);
        Setup = mods.Setup;
        Setup.Parts.CollectionChanged += (_, _) => ShowCard(); // It never says nothing needs the player while a tile on Mods needs a look.
        NextMove = mods.NextMove;
        NextMove.Watch(fixes.Status);
        NextMove.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(NextMoveCard.Move))
            {
                ShowCard();
            }
            else if (e.PropertyName == nameof(NextMoveCard.Facts) && NextMove.Facts is { } facts)
            {
                Guide.Follow(facts);
                ShowCard(); // It says how many mods are on.
            }
        };
        NewDownloads = mods.NewDownloads;
        Guide.Shelf.Watch(mods.Library.Mods);
        Guide.Shelf.AddPathsAsync = mods.Library.AddPathsAsync;
        Guide.Shelf.AddFailed = () => mods.Library.IsError;
        Guide.Shelf.OpenAddMods = mods.AddMods.OpenCommand;
        Guide.Downloads.Watch(mods.NewDownloads, Guide.Shelf);
        Guide.TakeOverAsync = _ => mods.NextMove.Kind == NextMoveKind.TakeOverWhatIsInTheGame ? mods.NextMove.TakeCommand.ExecuteAsync(null) : Task.CompletedTask;
        WorthALook.Watch(mods.NewDownloads, mods.Setup);
        Moment.Watch(mods.Activation.Change);
        Last.Watch(mods, fixes.Status, saves);
        History.Watch(mods.Changes, fixes.Status, saves);
        ShowCard();
        if (NextMove.Facts is { } known)
        {
            Guide.Follow(known);
        }
    }

    /// <summary>
    /// Starts over for <paramref name="profileName"/>: the game is being checked, or there is nothing to check without a profile.
    /// Until <see cref="ShowLoaded"/>, the tabs still have the last profile's mods, so nothing here speaks of them.
    /// </summary>
    public void Show(string? profileName)
    {
        _hasProfile = profileName is not null;
        _isLoading = _hasProfile;
        First.Show(_hasProfile);
        OnPropertyChanged(nameof(MarkMoves));
        OnPropertyChanged(nameof(ShowsFirstSteps));
        _check = null;
        Setup?.GameReadsElsewhere = false;
        NextSteps.Clear();
        Last.Forget();
        ShowCard();
    }

    /// <summary>
    /// Shows a finished check on the card, then the suggestions. A profile on a folder the game doesn't read can still
    /// start the game (ADR-0046), but nothing here may say all is well with its mods.
    /// </summary>
    public Task ShowReportAsync(string profileName, IReadOnlyList<DiagnosticIssue> issues, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(issues);
        _check = GameCheck.From(issues);
        Setup?.GameReadsElsewhere = _check.ModsElsewhere;
        _ = First.ShowReportAsync(issues); // Its lanterns light on their own time, not the check's.
        ShowCard();
        return NextSteps.ShowAsync(profileName, issues, cancellationToken);
    }

    /// <summary>Says <i>Checking your game</i> until the check asked for now ends, so nothing says ready for a change not yet checked.</summary>
    public void ShowChecking()
    {
        _check = null;
        ShowCard();
    }

    /// <summary>Ends a check: one that showed no report couldn't run, and the card says so instead of checking for ever.</summary>
    public void ShowCheckEnded()
    {
        if (_check is null)
        {
            _check = GameCheck.CouldNotRun;
            _ = First.ShowReportAsync(issues: null);
        }

        ShowCard();
    }

    /// <summary>The profile chosen has loaded, so the card and the last change are its own from here on.</summary>
    public void ShowLoaded()
    {
        _isLoading = false;
        _check = null; // One that ended meanwhile may be the last profile's.
        OnPropertyChanged(nameof(MarkMoves));
        OnPropertyChanged(nameof(ShowsFirstSteps));
        Last.ShowLoaded();
        ShowCard();
    }

    [RelayCommand]
    private Task TakeCardAsync(CancellationToken cancellationToken)
    {
        switch (Card.Action)
        {
            case HomeButton.TakeNextMove when NextMove is not null:
                return NextMove.TakeCommand.ExecuteAsync(null);
            case HomeButton.FinishTheChange:
                Last.AskToFinish();
                return Task.CompletedTask;
            case HomeButton.SeeProblems:
                return OpenAsync(HomeTarget.Diagnostics, cancellationToken);
            case HomeButton.GameFolders:
                return OpenAsync(HomeTarget.GameFolders, cancellationToken);
            case HomeButton.SeeMods:
                return OpenAsync(HomeTarget.ModsLibrary, cancellationToken);
            case HomeButton.FindYourGame:
                First.FindYourGameCommand.Execute(null);
                return Task.CompletedTask;
            default:
                return Task.CompletedTask;
        }
    }

    /// <summary>The card's other button, which only a change that stopped has: <i>Put it back</i>.</summary>
    [RelayCommand]
    private void TakeOther() => Last.AskToPutBack();

    [RelayCommand]
    private Task OpenAsync(HomeTarget target, CancellationToken cancellationToken) =>
        NavigateAsync is { } open ? open(target, cancellationToken) : Task.CompletedTask;

    private void ShowsChanged()
    {
        OnPropertyChanged(nameof(ShowsGuide));
        OnPropertyChanged(nameof(ShowsHeadline));
        OnPropertyChanged(nameof(MarkMoves));
    }

    // Before the Mods tab is watched, only whether there is a profile is known.
    private void ShowCard() =>
        Card = Moment.Card ?? (_isLoading
            ? HomeHeadlines.Checking
            : HomeHeadlines.For(NextMove?.Move ?? NextMoves.For(new NextMoveFacts(_hasProfile, false, false, 0, 0, 0)), _check, NextMove?.Facts?.On ?? 0, Setup?.Parts.Any(p => p.NeedsALook) ?? false));
}
