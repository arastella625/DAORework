using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Mods.Adoption;
using DAORework.Application.Profiles;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Adoption;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// The Mods tab's <i>Installed by hand</i> list (ROADMAP P2.5-02, ADR-0015): what in the profile's documents folder
/// DAORework could adopt, and what it cannot and why, from <see cref="ScanForAdoption"/>. Only reads.
/// </summary>
public sealed partial class HandInstalledViewModel : PageViewModel
{
    private readonly GetProfile _getProfile;
    private readonly ScanForAdoption _scan;
    private readonly ReadInstallOverride _installOverride;

    public HandInstalledViewModel(GetProfile getProfile, ScanForAdoption scan, ReadInstallOverride installOverride, ModAdoptionViewModel adoption, ILogger<HandInstalledViewModel> logger)
        : base(logger)
    {
        _getProfile = getProfile;
        _scan = scan;
        _installOverride = installOverride;
        Adoption = adoption;
    }

    /// <summary>Gets adopting the listed candidates (P3-04).</summary>
    public ModAdoptionViewModel Adoption { get; }

    public RowList<HandInstalledModRow> Candidates { get; } = [];

    /// <summary>Gets the section's name on the Mods tab, with how many mods could be adopted (P2.5-17).</summary>
    public string SectionHeader => Candidates.Count == 0 ? "Found in your game" : $"Found in your game ({Candidates.Count})";

    /// <summary>Gets a value indicating whether any candidate is ticked for <i>Adopt selected</i> (P2.5-13).</summary>
    public bool HasSelection => Candidates.Any(c => c.IsSelected);

    /// <summary>Gets a value indicating whether anything listed can be managed, so the selection buttons mean something.</summary>
    public bool HasManageable => Candidates.Any(c => c.CanManage);

    public ObservableCollection<HandInstalledModRow> NotAdoptable { get; } = [];

    [ObservableProperty]
    public partial string? ProfileName { get; set; }

    [ObservableProperty]
    public partial string? OfficialSummary { get; set; }

    /// <summary>Gets or sets what else <i>Look again</i> reads, such as the add-ins' priorities (P2.5-23).</summary>
    public Func<CancellationToken, Task>? AfterScanAsync { get; set; }

    public void Load(string? profileName)
    {
        ProfileName = profileName;
        ClearCandidates();
        NotAdoptable.Clear();
        OfficialSummary = null;
        Adoption.Load(profileName);
        ReportSuccess(string.Empty);
    }

    /// <summary>
    /// Reads the list without being asked (P2.5-16): when a profile is chosen and after every change elsewhere (an
    /// adoption, a rollback). It only reads. A profile with no documents folder yet shows an empty list, not an error.
    /// </summary>
    public Task RefreshAsync(CancellationToken cancellationToken = default) => GuardAsync(token => ReadAsync(quiet: true, token), cancellationToken);

    /// <summary>Plans adopting every ticked mod as one change, in the list's order (P2.5-13).</summary>
    [RelayCommand(CanExecute = nameof(HasSelection))]
    private Task AdoptSelectedAsync(CancellationToken cancellationToken) =>
        Adoption.PlanAdoptionAsync([.. Candidates.Where(c => c.IsSelected)], cancellationToken);

    [RelayCommand]
    private void SelectAll() => SetSelected(true);

    [RelayCommand]
    private void ClearSelection() => SetSelected(false);

    [RelayCommand]
    private async Task ScanAsync(CancellationToken cancellationToken)
    {
        await GuardAsync(token => ReadAsync(quiet: false, token), cancellationToken);
        if (AfterScanAsync is { } afterScan)
        {
            await afterScan(cancellationToken);
        }
    }

    private async Task ReadAsync(bool quiet, CancellationToken cancellationToken)
    {
        if (ProfileName is null)
        {
            return;
        }

        var request = new GetProfileRequest(ProfileName); // Read here, on the window's thread.
        if (!(await Task.Run(() => _getProfile.ExecuteAsync(request, cancellationToken), cancellationToken)).TryGetValue(out var profile, out var error))
        {
            ReportError(error);
        }
        else if (string.IsNullOrWhiteSpace(profile.UserDocumentsDirectory))
        {
            if (!quiet)
            {
                ReportError(new Error(DiagnosticCodes.ModDocumentsNotSet, $"Profile '{ProfileName}' has no documents folder.", "Set it on the Profile page."));
            }
        }
        else if (!(await Task.Run(() => _scan.ExecuteAsync(profile.UserDocumentsDirectory, cancellationToken), cancellationToken)).TryGetValue(out var scan, out error))
        {
            ReportError(error);
        }
        else
        {
            var gameFolder = await Task.Run(() => _installOverride.Execute(profile.InstallDirectory), cancellationToken);
            Show(scan);
            ShowGameFolder(gameFolder);
        }
    }

    private void SetSelected(bool selected)
    {
        foreach (var candidate in Candidates.Where(c => c.CanManage))
        {
            candidate.IsSelected = selected;
        }
    }

    private void OnCandidateChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(HandInstalledModRow.IsSelected))
        {
            SelectionChanged();
        }
    }

    private void SelectionChanged()
    {
        OnPropertyChanged(nameof(SectionHeader));
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(HasManageable));
        AdoptSelectedCommand.NotifyCanExecuteChanged();
    }

    private void ClearCandidates()
    {
        Unwatch();
        Candidates.Clear();
        SelectionChanged();
    }

    private void Unwatch()
    {
        foreach (var candidate in Candidates)
        {
            candidate.PropertyChanged -= OnCandidateChanged;
        }
    }

    private void Show(AdoptionScan scan)
    {
        Unwatch();
        NotAdoptable.Clear();
        var rows = scan.Candidates.Select(HandInstalledModRow.From).ToList();
        rows.ForEach(r => r.PropertyChanged += OnCandidateChanged);
        Candidates.ReplaceAll(rows);

        SelectionChanged();

        foreach (var exclusion in scan.Exclusions.Where(e => e.Reason != AdoptionExclusionReason.Official))
        {
            NotAdoptable.Add(HandInstalledModRow.From(exclusion));
        }

        var official = scan.Exclusions.Count(e => e.Reason == AdoptionExclusionReason.Official);
        OfficialSummary = official == 0 ? null : $"Official DLC ({Counted.Of(official, "add-in")}) is left as it is.";
        ReportStatus(scan.Candidates.Count == 0
            ? "Nothing found in your game needs managing."
            : $"{Counted.Of(scan.Candidates.Count, "mod")} can be managed here. Manage one, or tick several and manage them together; a preview shows first.");
    }

    /// <summary>Adds what the game folder's override holds (P2.5-22): listed, and only moved by the player.</summary>
    private void ShowGameFolder(Result<InstallOverrideContents> gameFolder)
    {
        if (!gameFolder.TryGetValue(out var contents, out var error))
        {
            ReportError(error);
            return;
        }

        foreach (var mod in contents.Mods)
        {
            Candidates.Add(HandInstalledModRow.From(mod));
        }

        SelectionChanged();
    }
}
