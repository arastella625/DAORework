using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>Worth a look</i> on Home (ADR-0050 §1, P2.10-06): the check's steps first, then mods waiting in the downloads
/// folder, then <i>Find the problem mod</i> once a mod is on. At most three, so Home stays one answer and a few things,
/// but never fewer than the check found: those are about the game, and one may be a warning. The list waits while the
/// check or the downloads are read again, and is left as it is when nothing changed, so a button doesn't move or lose
/// its focus under the player.
/// </summary>
public sealed partial class WorthALookViewModel : ObservableObject
{
    public const int MaxShown = 3;

    private NewDownloadsViewModel? _downloads;
    private SetupSummary? _setup;

    public WorthALookViewModel(NextStepsViewModel check)
    {
        ArgumentNullException.ThrowIfNull(check);
        Check = check;
        check.Steps.CollectionChanged += (_, _) => Fill();
        ((INotifyPropertyChanged)check).PropertyChanged += (_, _) => Fill();
    }

    /// <summary>Gets the steps from the last check of the game, and what it says when it finds none.</summary>
    public NextStepsViewModel Check { get; }

    public RowList<NextStep> Steps { get; } = [];

    [ObservableProperty]
    public partial bool HasContent { get; private set; }

    /// <summary>Gets a value indicating whether the check's message shows: always when it went wrong, and otherwise only with no steps.</summary>
    [ObservableProperty]
    public partial bool ShowsStatus { get; private set; }

    /// <summary>Follows the downloads waiting and whether a mod is on, once Home has the Mods tab.</summary>
    public void Watch(NewDownloadsViewModel downloads, SetupSummary setup)
    {
        ArgumentNullException.ThrowIfNull(downloads);
        ArgumentNullException.ThrowIfNull(setup);
        (_downloads, _setup) = (downloads, setup);
        downloads.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(NewDownloadsViewModel.HomeLine) or nameof(NewDownloadsViewModel.IsBusy) or nameof(NewDownloadsViewModel.IsError))
            {
                Fill();
            }
        };
        setup.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SetupSummary.HasModsOn))
            {
                Fill();
            }
        };
        Fill();
    }

    /// <summary>
    /// The steps to show: the check's, then mods waiting in the downloads (or that DAORework couldn't look there), then
    /// <i>Find the problem mod</i>.
    /// </summary>
    public static IReadOnlyList<NextStep> Compose(IReadOnlyList<NextStep> check, string? waiting, bool modsOn, bool couldNotLook = false)
    {
        ArgumentNullException.ThrowIfNull(check);
        IEnumerable<NextStep> steps = check;
        if (couldNotLook)
        {
            steps = steps.Append(new NextStep(NextStepKind.SeeNewDownloads, "DAORework couldn't look in your downloads", "Add mods says why, and lets you choose the folder.", "See why"));
        }
        else if (waiting is not null)
        {
            steps = steps.Append(new NextStep(NextStepKind.SeeNewDownloads, waiting, "They're on Mods, ready to add. Nothing changes in your game until you turn one on.", "See them"));
        }

        if (modsOn)
        {
            steps = steps.Append(new NextStep(NextStepKind.FindProblemMod, "Something going wrong in your game?", "This finds which mod is the cause, a few at a time.", "Find the problem mod"));
        }

        return [.. steps.Take(Math.Max(MaxShown, check.Count))];
    }

    // Each finishes by changing IsBusy, which fills the list once with what it found.
    private void Fill()
    {
        if (Check.IsBusy || _downloads?.IsBusy == true)
        {
            return;
        }

        var (waiting, couldNotLook) = _downloads is { } downloads ? (downloads.HomeLine, downloads.IsError) : (null, false);
        var steps = Compose([.. Check.Steps], waiting, _setup?.HasModsOn == true, couldNotLook);
        if (!steps.SequenceEqual(Steps))
        {
            Steps.ReplaceAll(steps);
        }

        ShowsStatus = !string.IsNullOrEmpty(Check.StatusMessage) && (Check.IsError || Steps.Count == 0);
        HasContent = Steps.Count > 0 || ShowsStatus;
    }

    [RelayCommand]
    private Task TakeAsync(NextStep step) => Check.TakeCommand.ExecuteAsync(step);
}
