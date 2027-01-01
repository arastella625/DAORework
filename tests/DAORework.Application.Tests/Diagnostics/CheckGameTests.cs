using DAORework.Application.Diagnostics;
using DAORework.Application.Profiles;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Diagnostics;
using DAORework.Core.Profiles;
using DAORework.Core.Support;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DAORework.Application.Tests.Diagnostics;

/// <summary>A check for the window: kept as the command line keeps one, and shown with the user's name taken out.</summary>
public sealed class CheckGameTests
{
    private readonly InMemoryProfileRepository _repository = new();
    private readonly FakeKnownFolders _knownFolders = new();
    private readonly FakeReportWriter _writer = new();

    [Fact]
    public async Task Execute_KeepsTheReportAsItIs_AndShowsItWithTheUsersNameTakenOut()
    {
        _repository.Profiles["A"] = new RuntimeProfile { Name = "A" };
        var saves = Path.Combine(_knownFolders.UserProfile, "Documents", "BioWare", "Dragon Age", "Characters");

        var check = (await CreateUseCase(new SaysRule(saves)).ExecuteAsync(new CheckGameRequest("A"))).Value;

        Assert.Equal(("report-1.json", check.Report), (check.ReportPath, _writer.Written.Single()));
        Assert.Contains(saves, check.Report.Issues[0].Message, StringComparison.Ordinal); // The kept report is the check's own.
        var shown = check.Shown[0];
        Assert.DoesNotContain(_knownFolders.UserProfile, shown.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(_knownFolders.UserProfile, shown.Recommendation, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(PathRedactor.Placeholder, shown.Message, StringComparison.Ordinal);
        Assert.Equal((check.Report.Issues[0].Code, check.Report.Issues[0].Severity), (shown.Code, shown.Severity));
        Assert.Equal(check.Report.Issues.Count, check.Shown.Count);
    }

    [Fact]
    public async Task Execute_ForAProfileThatsGone_SaysSo_AndKeepsNoReport()
    {
        var check = await CreateUseCase(new SaysRule("x")).ExecuteAsync(new CheckGameRequest("Nope"));

        Assert.Equal(DiagnosticCodes.ProfileNotFound, check.Error!.Code);
        Assert.Empty(_writer.Written);
    }

    private CheckGame CreateUseCase(IDiagnosticRule rule) =>
        new(new GetProfile(_repository), new RunDiagnostics([rule], new FakeTimeProvider()), _writer, _knownFolders);

    private sealed class SaysRule(string folder) : IDiagnosticRule
    {
        public Task<IReadOnlyList<DiagnosticIssue>> EvaluateAsync(RuntimeProfile profile, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DiagnosticIssue>>(
                [new DiagnosticIssue(DiagnosticSeverity.Warning, DiagnosticCodes.SavesEmptyFile, $"{folder} holds an empty save.", $"Load another from {folder}.")]);
    }
}
