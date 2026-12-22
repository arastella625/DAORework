using DAORework.Core.Diagnostics;

namespace DAORework.Core.Mods;

/// <summary>
/// The Hall's three lanterns (ADR-0072 §2), read from the first check of the game: its game, its saves and mods, and
/// nothing else in the way. Only an error puts a lantern out, as only an error stops the game. Pure.
/// </summary>
public static class HallChecks
{
    /// <summary>What finding the game rests on: its folder and its program.</summary>
    private static readonly HashSet<string> _game =
    [
        DiagnosticCodes.InstallDirectoryMissing,
        DiagnosticCodes.InstallDirectoryNotFound,
        DiagnosticCodes.GameExecutableMissing,
        DiagnosticCodes.GameExecutableNotFound,
    ];

    /// <summary>What finding the saves and mods rests on: the documents folder.</summary>
    private static readonly HashSet<string> _documents =
    [
        DiagnosticCodes.DocumentsDirectoryNotFound,
        DiagnosticCodes.DocumentsDirectoryElsewhere,
        DiagnosticCodes.DocumentsOneDriveRedirected,
        DiagnosticCodes.DocumentsNotTheGames,
        DiagnosticCodes.ModDocumentsNotSet,
    ];

    /// <summary>The three, in the order they light.</summary>
    public static IReadOnlyList<HallCheck> For(IReadOnlyList<DiagnosticIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(issues);
        var errors = issues.Where(issue => issue.Severity == DiagnosticSeverity.Error).Select(issue => issue.Code).ToList();
        return
        [
            new("Your game", !errors.Any(_game.Contains)),
            new("Your saves and mods", !errors.Any(_documents.Contains)),
            new("Nothing in the way", errors.All(code => _game.Contains(code) || _documents.Contains(code))),
        ];
    }

    /// <summary>How many lanterns light: each in turn, so one that can't stops the rest after it.</summary>
    public static int Lit(IReadOnlyList<HallCheck> checks)
    {
        ArgumentNullException.ThrowIfNull(checks);
        var first = checks.ToList().FindIndex(check => !check.Passed);
        return first < 0 ? checks.Count : first;
    }
}
