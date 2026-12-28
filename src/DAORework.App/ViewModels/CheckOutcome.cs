using DAORework.Core.Diagnostics;

namespace DAORework.App.ViewModels;

/// <summary>
/// What a check of the game found, as Settings › <i>Troubleshooting</i> says it (MOCK-PASSES M7): what's wrong first,
/// the errors before the warnings, then what's fine, each in the window's words (<see cref="CheckWords"/>).
/// </summary>
public sealed record CheckOutcome(IReadOnlyList<CheckLine> Wrong, IReadOnlyList<CheckLine> Fine)
{
    public string Headline => Wrong.Count switch
    {
        0 => "Nothing looks wrong",
        1 => "1 thing needs a look",
        var count => $"{count} things need a look",
    };

    public bool HasWrong => Wrong.Count > 0;

    /// <summary>Gets the check's own words for everything wrong, for the one <i>Details</i> under it all.</summary>
    public string WrongDetails => string.Join("\n", Wrong.Select(line => line.Details));

    public static CheckOutcome From(IEnumerable<DiagnosticIssue> issues)
    {
        var all = issues.ToList();
        return new(
            [.. Lines(all.Where(issue => issue.Severity != DiagnosticSeverity.Info)).OrderByDescending(line => line.Severity)], // Stable: the rules' order is kept.
            [.. Lines(all.Where(issue => issue.Severity == DiagnosticSeverity.Info))]);
    }

    // Findings said the same way become one line where the first of them was; the rest keep their own words, one each.
    private static List<CheckLine> Lines(IEnumerable<DiagnosticIssue> issues)
    {
        var lines = new List<CheckLine>();
        foreach (var issue in issues)
        {
            if (CheckWords.For(issue) is not { } words)
            {
                lines.Add(new CheckLine(issue.Severity, issue.Message, issue.Recommendation, [issue]));
                continue;
            }

            var index = lines.FindIndex(line => line.Says == words.Says);
            if (index < 0)
            {
                lines.Add(new CheckLine(issue.Severity, words.Says, words.Advice, [issue]));
            }
            else
            {
                var same = lines[index];
                lines[index] = same with { Severity = (DiagnosticSeverity)Math.Max((int)same.Severity, (int)issue.Severity), Found = [.. same.Found, issue] };
            }
        }

        return lines;
    }
}
