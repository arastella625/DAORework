using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;

namespace DAORework.Core.Mods.Safety;

/// <summary>
/// What is said about a library mod's safety (ADR-0018), worded once for the CLI and the window: its antivirus
/// verdict, the program files it holds, and how its download compares with the catalog's known downloads.
/// </summary>
public static class LibraryEntryNotes
{
    /// <summary>The antivirus verdict, never worded as "safe".</summary>
    public static string Scan(LibraryEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Scan.Status == MalwareScanStatus.NoThreatFound ? $"Antivirus: {entry.Scan.Detail}" : $"Not scanned: {entry.Scan.Detail}";
    }

    /// <summary>
    /// The program files the mod holds, or null when it holds none. Only a mod that runs inside the game puts them in the
    /// game's folder, after the player says they trust it (ADR-0033 §3); any other mod's stay in the library.
    /// </summary>
    public static string? Programs(LibraryEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var programs = entry.Mod.Files.Where(ProgramFiles.IsProgram).Select(f => f.RelativePath).ToList();
        if (entry.Mod.Kind == ModKind.GameProgram && programs.Count > 0)
        {
            return $"It runs its own program inside the game ({string.Join(", ", programs)}). Turning it on asks first whether you trust it.";
        }

        if (programs.Count > 0 && IsKeptAsAnOverrideMod(entry))
        {
            return $"It runs inside the game, but it was added before DAORework knew that, so its programs ({string.Join(", ", programs)}) are left out. Turn it off if it's on, add its download again, then turn it on.";
        }

        return programs.Count == 0
            ? null
            : $"It holds {programs.Count} program file(s) ({string.Join(", ", programs)}). They stay in the library: a mod like this never installs them.";
    }

    /// <summary>
    /// Whether an entry saved as an override mod would be a mod that runs inside the game if it were added now (ADR-0033
    /// §6a). Only a download can: files taken over from override stay override files.
    /// </summary>
    private static bool IsKeptAsAnOverrideMod(LibraryEntry entry) =>
        entry.Mod.Kind == ModKind.Override
        && entry.Origin.Kind == ModOriginKind.Download
        && GameProgramLayout.Matches([.. entry.Mod.Files.Select(f => f.RelativePath)]);

    /// <summary>A known download, or a known mod imported from a folder; null otherwise.</summary>
    public static string? Download(DownloadCheck check)
    {
        ArgumentNullException.ThrowIfNull(check);
        return check switch
        {
            { Kind: DownloadCheckKind.Matches, Item: { } item } => $"Matches the known download of {item.Name} {check.Version}.",
            { Kind: DownloadCheckKind.FromAFolder, Item: { } item } =>
                $"It was imported from a folder, so it cannot be compared with the known downloads of {item.Name}. Import the download itself to check it.",
            _ => null,
        };
    }

    /// <summary>The warning for a download that differs from every known one of its mod; null otherwise.</summary>
    public static DiagnosticIssue? DownloadWarning(LibraryEntry entry, DownloadCheck check)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(check);
        return check is { Kind: DownloadCheckKind.Differs, Item: { } item }
            ? new DiagnosticIssue(
                DiagnosticSeverity.Warning,
                DiagnosticCodes.ModSafetyDownloadDiffers,
                $"{entry.SourceName} differs from the known downloads of {item.Name}.",
                $"Unless it is a newer version, get it from {item.Source}")
            : null;
    }
}
