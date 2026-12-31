using DAORework.Core.Diagnostics;

namespace DAORework.Core.Mods;

/// <summary>
/// The Hall's three lanterns (ADR-0072 §2), read from the first check of the game: its game, its saves and mods, and
/// nothing else in the way. An error puts a lantern out, and so does a warning that makes its words untrue. Pure.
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
        DiagnosticCodes.ProtonPrefixMissing,
    ];

    /// <summary>
    /// The warnings that count: the saves folder is missing or isn't the game's, or the game lacks something it needs.
    /// Each can be put right, as the Hall stays until all three are lit. OneDrive's isn't here: the folder was found, and
    /// a player may keep it there for good.
    /// </summary>
    private static readonly HashSet<string> _warnings =
    [
        DiagnosticCodes.DocumentsDirectoryNotFound,
        DiagnosticCodes.DocumentsDirectoryElsewhere,
        DiagnosticCodes.DocumentsNotTheGames,
        DiagnosticCodes.ProtonPrefixMissing,
        DiagnosticCodes.DirectXRuntimeMissing,
        DiagnosticCodes.VcRedistMissing,
        DiagnosticCodes.SteamExecutablePatched,
    ];

    /// <summary>The three, in the order they light.</summary>
    public static IReadOnlyList<HallCheck> For(IReadOnlyList<DiagnosticIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(issues);
        var found = issues.Where(PutsOut).Select(issue => issue.Code).ToList();
        return
        [
            new("Your game", !found.Any(_game.Contains)),
            new("Your saves and mods", !found.Any(_documents.Contains)),
            new("Nothing in the way", found.All(code => _game.Contains(code) || _documents.Contains(code))),
        ];
    }

    /// <summary>How many lanterns light: each in turn, so one that can't stops the rest after it.</summary>
    public static int Lit(IReadOnlyList<HallCheck> checks)
    {
        ArgumentNullException.ThrowIfNull(checks);
        var first = checks.ToList().FindIndex(check => !check.Passed);
        return first < 0 ? checks.Count : first;
    }

    private static bool PutsOut(DiagnosticIssue issue) =>
        issue.Severity == DiagnosticSeverity.Error || (issue.Severity == DiagnosticSeverity.Warning && _warnings.Contains(issue.Code));
}
