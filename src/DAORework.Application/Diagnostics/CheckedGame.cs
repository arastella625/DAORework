using DAORework.Core.Diagnostics;

namespace DAORework.Application.Diagnostics;

/// <summary>
/// A check of the game: its <paramref name="Report"/> as kept at <paramref name="ReportPath"/>, and the same findings as
/// the window shows them (<paramref name="Shown"/>), with the user's name taken out of their paths.
/// </summary>
public sealed record CheckedGame(DiagnosticReport Report, string ReportPath, IReadOnlyList<DiagnosticIssue> Shown);
