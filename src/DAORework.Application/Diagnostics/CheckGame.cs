using DAORework.Application.Abstractions;
using DAORework.Application.Profiles;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Support;

namespace DAORework.Application.Diagnostics;

/// <summary>
/// Checks a profile's game for the window (Settings › <i>Troubleshooting</i>): runs every rule, keeps the report as the
/// command line's <c>diagnose</c> does, and gives the findings to show with the user's name taken out of their paths, as
/// <i>Copy details</i> and the bug-report file do (#415 is a name this can't find).
/// </summary>
public sealed class CheckGame
{
    private readonly GetProfile _getProfile;
    private readonly RunDiagnostics _runDiagnostics;
    private readonly IDiagnosticReportWriter _reportWriter;
    private readonly IKnownFolders _knownFolders;

    public CheckGame(GetProfile getProfile, RunDiagnostics runDiagnostics, IDiagnosticReportWriter reportWriter, IKnownFolders knownFolders)
    {
        _getProfile = getProfile;
        _runDiagnostics = runDiagnostics;
        _reportWriter = reportWriter;
        _knownFolders = knownFolders;
    }

    public async Task<Result<CheckedGame>> ExecuteAsync(CheckGameRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!(await _getProfile.ExecuteAsync(new GetProfileRequest(request.ProfileName), cancellationToken)).TryGetValue(out var profile, out var error)
            || !(await _runDiagnostics.ExecuteAsync(new RunDiagnosticsRequest(profile), cancellationToken)).TryGetValue(out var report, out error))
        {
            return Result.Failure<CheckedGame>(error);
        }

        var reportPath = await _reportWriter.WriteAsync(report, cancellationToken);
        var redactor = PathRedactor.ForUserProfile(_knownFolders.UserProfile);
        IReadOnlyList<DiagnosticIssue> shown =
        [
            .. report.Issues.Select(issue => issue with
            {
                Message = redactor.Redact(issue.Message),
                Recommendation = issue.Recommendation is null ? null : redactor.Redact(issue.Recommendation),
            }),
        ];
        return Result.Success(new CheckedGame(report, reportPath, shown));
    }
}
