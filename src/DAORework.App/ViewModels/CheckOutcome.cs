using DAORework.Core.Diagnostics;

namespace DAORework.App.ViewModels;

/// <summary>
/// What a check of the game found, as Settings › <i>Troubleshooting</i> says it (MOCK-PASSES M7): what's wrong first,
/// the errors before the warnings, then what's fine.
/// </summary>
public sealed record CheckOutcome(IReadOnlyList<DiagnosticIssue> Wrong, IReadOnlyList<DiagnosticIssue> Fine)
{
    public string Headline => Wrong.Count switch
    {
        0 => "Nothing looks wrong",
        1 => "1 thing needs a look",
        var count => $"{count} things need a look",
    };

    public static CheckOutcome From(IEnumerable<DiagnosticIssue> issues)
    {
        var all = issues.ToList();
        return new(
            [.. all.Where(issue => issue.Severity != DiagnosticSeverity.Info).OrderByDescending(issue => issue.Severity)], // Stable: the rules' order is kept.
            [.. all.Where(issue => issue.Severity == DiagnosticSeverity.Info)]);
    }
}
