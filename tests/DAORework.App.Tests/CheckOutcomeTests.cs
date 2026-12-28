using DAORework.App.ViewModels;
using DAORework.Core.Diagnostics;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>What a check found, as Troubleshooting says it (MOCK-PASSES M7): what's wrong first, then what's fine.</summary>
public sealed class CheckOutcomeTests
{
    [Fact]
    public void From_PutsErrorsBeforeWarnings_KeepsTheRulesOrderWithinEach_AndLeavesWhatsFineApart()
    {
        DiagnosticIssue[] issues =
        [
            new(DiagnosticSeverity.Info, "FINE_1", "Fine one."),
            new(DiagnosticSeverity.Warning, "WARN_1", "First warning."),
            new(DiagnosticSeverity.Error, "ERR_1", "First error."),
            new(DiagnosticSeverity.Warning, "WARN_2", "Second warning."),
            new(DiagnosticSeverity.Info, "FINE_2", "Fine two."),
            new(DiagnosticSeverity.Error, "ERR_2", "Second error."),
        ];

        var outcome = CheckOutcome.From(issues);

        Assert.Equal(["ERR_1", "ERR_2", "WARN_1", "WARN_2"], outcome.Wrong.SelectMany(line => line.Codes));
        Assert.Equal(["FINE_1", "FINE_2"], outcome.Fine.SelectMany(line => line.Codes));
    }

    [Theory]
    [InlineData(0, "Nothing looks wrong")]
    [InlineData(1, "1 thing needs a look")]
    [InlineData(3, "3 things need a look")]
    public void Headline_CountsOnlyWhatsWrong(int wrong, string expected)
    {
        var issues = Enumerable.Range(0, wrong)
            .Select(index => new DiagnosticIssue(DiagnosticSeverity.Warning, $"WARN_{index}", "Something."))
            .Append(new DiagnosticIssue(DiagnosticSeverity.Info, "FINE", "Fine."));

        Assert.Equal(expected, CheckOutcome.From(issues).Headline);
    }
}
