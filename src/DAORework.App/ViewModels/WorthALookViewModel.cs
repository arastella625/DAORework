using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>Worth a look</i> on Home (ADR-0050 §1, P2.10-06): the check's steps first, then mods waiting in the downloads
/// folder, then <i>Find the problem mod</i> once a mod is on. At most three, so Home stays one answer and a few things.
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
            if (e.PropertyName == nameof(NewDownloadsViewModel.HomeLine))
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

    private void Fill()
    {
        IEnumerable<NextStep> steps = Check.Steps;
        if (_downloads?.HomeLine is { } waiting)
        {
            steps = steps.Append(new NextStep(NextStepKind.SeeNewDownloads, waiting, "They're on Mods, ready to add. Nothing changes in your game until you turn one on.", "See them"));
        }

        if (_setup?.HasModsOn == true)
        {
            steps = steps.Append(new NextStep(NextStepKind.FindProblemMod, "Something going wrong in your game?", "This finds which mod is the cause, a few at a time.", "Find the problem mod"));
        }

        Steps.ReplaceAll(steps.Take(MaxShown));
        HasContent = Steps.Count > 0 || Check.HasContent;
        ShowsStatus = !string.IsNullOrEmpty(Check.StatusMessage) && (Check.IsError || Steps.Count == 0);
    }

    [RelayCommand]
    private Task TakeAsync(NextStep step) => Check.TakeCommand.ExecuteAsync(step);
}
