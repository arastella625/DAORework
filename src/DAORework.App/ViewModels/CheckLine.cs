using DAORework.Core.Diagnostics;

namespace DAORework.App.ViewModels;

/// <summary>
/// One line of what the check found, as the window says it (<see cref="CheckWords"/>): what it is, what to do, and the
/// check's own words with their codes for <i>Details</i>. Findings the window says the same way share one line.
/// </summary>
public sealed record CheckLine(DiagnosticSeverity Severity, string Says, string? Advice, IReadOnlyList<DiagnosticIssue> Found)
{
    public IEnumerable<string> Codes => Found.Select(issue => issue.Code).Distinct(StringComparer.Ordinal);

    /// <summary>Gets the check's own words, one finding a line, each with its code.</summary>
    public string Details => string.Join(
        '\n',
        Found.Select(issue => string.IsNullOrWhiteSpace(issue.Recommendation)
            ? $"{issue.Message} ({issue.Code})"
            : $"{issue.Message} {issue.Recommendation} ({issue.Code})"));
}
