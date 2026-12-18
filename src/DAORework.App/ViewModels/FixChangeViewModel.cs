using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Fixes;
using DAORework.Application.Profiles;
using DAORework.Core.Common;
using DAORework.Core.Fixes;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// Turning the 4 GB patch and DXVK on and off from Fixes (P2.5-06), as <c>fixes apply</c> and <c>fixes remove</c> do
/// (ADR-0013): a switch opens the plan on a sheet in the window's middle (ADR-0066 §4), a blocked plan can't be applied,
/// and nothing changes until it's agreed to; the change is backed up and journaled. DXVK is set up from a file the
/// player downloaded, chosen on the same sheet.
/// </summary>
public sealed partial class FixChangeViewModel : PageViewModel
{
    private readonly GetProfile _getProfile;
    private readonly PlanFix _plan;
    private readonly ApplyFix _apply;
    private (string Install, PlannedFix Planned)? _pending;
    private int _asked; // One more each time the sheet closes, so a plan still being worked out then is dropped.

    public FixChangeViewModel(GetProfile getProfile, PlanFix plan, ApplyFix apply, DxvkSetupViewModel setup, ILogger<FixChangeViewModel> logger)
        : base(logger)
    {
        ArgumentNullException.ThrowIfNull(setup);
        _getProfile = getProfile;
        _plan = plan;
        _apply = apply;
        Setup = setup;
        setup.ChosenAsync = (release, token) => PlanAsync(FixIds.Dxvk, FixChangeKind.Apply, release, token);
    }

    /// <summary>Gets or sets what runs after a change was applied, such as reading the status again.</summary>
    public Func<CancellationToken, Task>? AfterChangeAsync { get; set; }

    public DxvkSetupViewModel Setup { get; }

    /// <summary>Gets what the change does, in a player's words.</summary>
    public ObservableCollection<string> Lines { get; } = [];

    /// <summary>Gets what stops the change, if anything does: it can't be applied until they're gone.</summary>
    public ObservableCollection<string> Problems { get; } = [];

    /// <summary>Gets what the plan notes besides, such as a file left as it is.</summary>
    public ObservableCollection<string> Notes { get; } = [];

    /// <summary>Gets each file and what happens to it, as <c>fixes apply --dry-run</c> prints it, under <i>Show details</i>.</summary>
    public ObservableCollection<string> PlanLines { get; } = [];

    [ObservableProperty]
    public partial string? ProfileName { get; set; }

    /// <summary>Gets or sets a value indicating whether the sheet is up: a plan is shown, or DXVK is being set up.</summary>
    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    [ObservableProperty]
    public partial string? PlanTitle { get; set; }

    [ObservableProperty]
    public partial string? ApplyLabel { get; set; }

    [ObservableProperty]
    public partial bool ShowDetails { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ApplyCommand))]
    public partial bool CanApply { get; set; }

    public void Load(string? profileName)
    {
        ProfileName = profileName;
        Close();
        ReportSuccess(string.Empty);
    }

    [RelayCommand]
    private Task ApplyLargeAddressAwareAsync(CancellationToken cancellationToken) => PlanAsync(FixIds.LargeAddressAware, FixChangeKind.Apply, null, cancellationToken);

    [RelayCommand]
    private Task RemoveLargeAddressAwareAsync(CancellationToken cancellationToken) => PlanAsync(FixIds.LargeAddressAware, FixChangeKind.Remove, null, cancellationToken);

    /// <summary>Opens the sheet on its two steps: where to download DXVK, and choosing the file.</summary>
    [RelayCommand]
    private void InstallDxvk()
    {
        Close();
        ReportSuccess(string.Empty);
        Setup.IsShown = true;
        Show(FixIds.Dxvk, FixChangeKind.Apply);
        IsOpen = true;
    }

    [RelayCommand]
    private Task RemoveDxvkAsync(CancellationToken cancellationToken) => PlanAsync(FixIds.Dxvk, FixChangeKind.Remove, null, cancellationToken);

    [RelayCommand(CanExecute = nameof(CanApply))]
    private Task ApplyAsync(CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                if (_pending is not { } pending)
                {
                    return;
                }

                Close();
                var result = await Task.Run(() => _apply.ExecuteAsync(new ApplyFixRequest(pending.Install, pending.Planned), token), token);
                if (AfterChangeAsync is not null)
                {
                    await AfterChangeAsync(token);
                }

                if (!result.TryGetValue(out var outcome, out var error))
                {
                    ReportError(error with { Message = $"The change didn't finish: {error.Message}" });
                    return;
                }

                ReportSuccess(outcome.Report is not null
                    ? $"Done. {FixWords.Undo}"
                    : "Nothing needed changing in your game folder.");
            },
            cancellationToken);

    [RelayCommand]
    private void CancelPlan()
    {
        Close();
        ReportSuccess("Nothing was changed.");
    }

    // A switch's plan that can't be made is said on the page, as there's nothing to show; while DXVK is set up, on its
    // sheet, whatever went wrong, as the sheet is over the page.
    private async Task PlanAsync(string fix, FixChangeKind kind, string? source, CancellationToken cancellationToken)
    {
        var asked = _asked; // As it is now, as the plan may wait for the game's check first.
        await GuardAsync(token => PlanOnceAsync(fix, kind, source, asked, token), cancellationToken);
        if (Setup.IsShown && IsError)
        {
            Setup.CouldNotPlan(StatusMessage);
            ReportSuccess(string.Empty);
        }
    }

    private async Task PlanOnceAsync(string fix, FixChangeKind kind, string? source, int asked, CancellationToken token)
    {
        ClearPlan();
        ReportSuccess(string.Empty);
        if (!(await ProfileInstall.ForAsync(_getProfile, ProfileName, token)).TryGetValue(out var install, out var error)
            || !(await Task.Run(() => _plan.ExecuteAsync(new PlanFixRequest(install, fix, kind, source), token), token)).TryGetValue(out var planned, out error))
        {
            CouldNotPlan(error, asked);
            return;
        }

        if (asked != _asked)
        {
            return; // Cancelled meanwhile.
        }

        Show(fix, kind);
        Fill(planned);
        _pending = (install, planned);
        IsOpen = true;

        // A plan that only brings the record up to date changes nothing on disk, so it may go ahead, as in the CLI.
        CanApply = !planned.Plan.Change.IsBlocked;
    }

    private void CouldNotPlan(Error error, int asked)
    {
        if (asked != _asked)
        {
            return; // Cancelled meanwhile.
        }

        if (!Setup.IsShown)
        {
            Close();
        }

        ReportError(error);
    }

    private void Show(string fix, FixChangeKind kind)
    {
        PlanTitle = FixWords.Title(fix, kind);
        ApplyLabel = FixWords.Button(fix, kind);
        Lines.Clear();
        foreach (var line in FixWords.Lines(fix, kind))
        {
            Lines.Add(line);
        }
    }

    private void Fill(PlannedFix planned)
    {
        foreach (var (list, lines) in new (ObservableCollection<string> List, IEnumerable<string> Lines)[]
        {
            (PlanLines, FixPlanText.Render(planned.Plan, planned.FixName)),
            (Problems, planned.Plan.Change.Blockers.Select(b => b.Message)),
            (Notes, planned.Notes),
        })
        {
            foreach (var line in lines)
            {
                list.Add(line);
            }
        }
    }

    private void Close()
    {
        _asked++;
        ClearPlan();
        Setup.Close();
        (IsOpen, PlanTitle, ShowDetails) = (false, null, false);
        Lines.Clear();
    }

    private void ClearPlan()
    {
        _pending = null;
        PlanLines.Clear();
        Problems.Clear();
        Notes.Clear();
        CanApply = false;
    }
}
