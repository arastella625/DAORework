using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Abstractions;
using DAORework.Application.Diagnostics;
using DAORework.Application.Profiles;
using DAORework.Application.Support;
using DAORework.Core.Diagnostics;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>The diagnostics page: runs the rules for the selected profile and lists the issues; the report goes to disk as in the CLI.</summary>
public sealed partial class DiagnosticsPageViewModel : PageViewModel
{
    private readonly GetProfile _getProfile;
    private readonly RunDiagnostics _runDiagnostics;
    private readonly IDiagnosticReportWriter _reportWriter;
    private readonly ExportSupportBundle _exportSupportBundle;

    public DiagnosticsPageViewModel(
        GetProfile getProfile,
        RunDiagnostics runDiagnostics,
        IDiagnosticReportWriter reportWriter,
        ExportSupportBundle exportSupportBundle,
        ILogger<DiagnosticsPageViewModel> logger)
        : base(logger)
    {
        _getProfile = getProfile;
        _runDiagnostics = runDiagnostics;
        _reportWriter = reportWriter;
        _exportSupportBundle = exportSupportBundle;
    }

    public ObservableCollection<DiagnosticIssue> Issues { get; } = [];

    /// <summary>Gets or sets what runs once a report is shown, such as working out the next steps (P2.5-07).</summary>
    public Func<string, IReadOnlyList<DiagnosticIssue>, CancellationToken, Task>? AfterReportAsync { get; set; }

    [ObservableProperty]
    public partial string? ProfileName { get; set; }

    [ObservableProperty]
    public partial bool HasReport { get; set; }

    [ObservableProperty]
    public partial bool CanLaunch { get; set; }

    [ObservableProperty]
    public partial string? ReportPath { get; set; }

    [ObservableProperty]
    public partial string? BundlePath { get; set; }

    /// <summary>Gets what saving the bug-report file did, said by its button rather than with the check.</summary>
    [ObservableProperty]
    public partial string? BundleMessage { get; private set; }

    [ObservableProperty]
    public partial bool BundleFailed { get; private set; }

    /// <summary>Gets what the last check found, what's wrong first; null until a check has run.</summary>
    [ObservableProperty]
    public partial CheckOutcome? Outcome { get; private set; }

    public void Load(string? profileName)
    {
        ProfileName = profileName;
        Issues.Clear();
        HasReport = false;
        Outcome = null;
        CanLaunch = false;
        ReportPath = null;
        BundlePath = null;
        BundleMessage = null;
        ReportSuccess(string.Empty);
    }

    [RelayCommand]
    private Task ExportSupportBundleAsync(CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                if (ProfileName is null)
                {
                    return;
                }

                var request = new ExportSupportBundleRequest(ProfileName, ToDesktop: true); // Read here, on the window's thread.
                var result = await Task.Run(() => _exportSupportBundle.ExecuteAsync(request, token), token);
                BundleFailed = !result.TryGetValue(out var saved, out var error);
                BundlePath = saved?.Path;
                BundleMessage = (saved, error) switch
                {
                    ({ InFolderAsked: true }, _) => "Saved to your desktop. Look through it before you share it.",
                    (not null, _) => "Your desktop couldn't take it, so it's in DAORework's own folder: Details says where. Look through it before you share it.",
                    _ => Describe(error!), // Not saved, so there's an error.
                };
            },
            cancellationToken);

    [RelayCommand]
    private Task RunDiagnosticsAsync(CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                if (ProfileName is not { } profileName)
                {
                    return;
                }

                var profileResult = await Task.Run(() => _getProfile.ExecuteAsync(new GetProfileRequest(profileName), token), token);
                if (!profileResult.TryGetValue(out var profile, out var error))
                {
                    ReportError(error);
                    return;
                }

                var report = (await Task.Run(() => _runDiagnostics.ExecuteAsync(new RunDiagnosticsRequest(profile), token), token)).Value;
                ReportPath = await Task.Run(() => _reportWriter.WriteAsync(report, token), token);
                if (profileName != ProfileName)
                {
                    return; // Another profile was chosen while this one was checked; its own check follows.
                }

                Issues.Clear();
                foreach (var issue in report.Issues)
                {
                    Issues.Add(issue);
                }

                CanLaunch = report.CanLaunch;
                Outcome = CheckOutcome.From(report.Issues);
                HasReport = true;
                ReportStatus(report.CanLaunch ? "The profile can launch." : "The profile cannot launch until the errors are fixed.");
                if (AfterReportAsync is not null)
                {
                    await AfterReportAsync(profileName, report.Issues, token);
                }
            },
            cancellationToken);
}
