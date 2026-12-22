using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Safety;

namespace DAORework.Core.Saves;

/// <summary>
/// What a backup may hold before any of it is put back (ADR-0068 §1): one <c>manifest.json</c>, and files that each go to
/// their own place under <c>Characters</c>. Anyone can drop a zip into the folder of backups, so one bad entry refuses it
/// whole. A program under another name is found by its first bytes, when the file is read. Pure.
/// </summary>
public static class SaveBackupEntryRules
{
    public const string ManifestName = "manifest.json";
    public const string FolderPrefix = "Characters/";

    /// <summary>What a file being put back is called until it's whole: never the name of a save.</summary>
    public const string UnfinishedSuffix = ".daorework-putback.tmp";

    private static readonly StringComparer _paths = StringComparer.OrdinalIgnoreCase; // Windows' own rule for two names.

    /// <param name="entries">Every entry in the zip, by its full name.</param>
    /// <returns>The files under <c>Characters</c>, by where they go there, or why the backup can't be used.</returns>
    public static Result<IReadOnlyList<SaveBackupEntry>> Check(IReadOnlyList<SaveBackupEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (entries.Count(e => e.Path == ManifestName) != 1)
        {
            return Refused("it isn't a backup DAORework made.");
        }

        var files = entries.Where(e => e.Path != ManifestName).ToList();
        if (!files.TrueForAll(IsUnderCharacters))
        {
            return Refused("it has a file that doesn't belong in your saves folder.");
        }

        var saves = files.Select(e => e with { Path = e.Path[FolderPrefix.Length..] }).ToList();
        var taken = new HashSet<string>(saves.Select(e => e.Path), _paths);
        if (taken.Count != saves.Count || saves.Exists(e => FoldersOf(e.Path).Any(taken.Contains)))
        {
            return Refused("it has two files for the same place.");
        }

        return saves.Find(e => ProgramFiles.IsProgram(e.Path)) is { } program
            ? HasProgram(program.Path)
            : Result.Success<IReadOnlyList<SaveBackupEntry>>(saves);
    }

    /// <summary>Whether <paramref name="path"/> names a place under <c>Characters</c>, by the same rules as a file in the backup.</summary>
    public static bool IsPlace(string path) => IsUnderCharacters(new SaveBackupEntry(FolderPrefix + path, 0, default));

    /// <summary>Why a backup with a program in it is refused. <paramref name="path"/> has passed the other rules, so it can be shown.</summary>
    public static Result<IReadOnlyList<SaveBackupEntry>> HasProgram(string path) => Refused($"it has a program in it, {path}, and a save never does.");

    private static Result<IReadOnlyList<SaveBackupEntry>> Refused(string why) =>
        Result.Failure<IReadOnlyList<SaveBackupEntry>>(new Error(DiagnosticCodes.SaveBackupUnsafeEntry, $"This backup can't be used: {why} Nothing was changed.", "Choose another backup."));

    private static bool IsUnderCharacters(SaveBackupEntry entry) =>
        entry.SizeBytes >= 0
        && entry.Path.StartsWith(FolderPrefix, StringComparison.Ordinal)
        && ModPath.IsSafe(entry.Path)
        && WindowsFileNames.AreKept(entry.Path)
        && !entry.Path.Any(c => c < ' ' || c is '<' or '>' or '"' or '|' or '?' or '*') // Windows has no such names.
        && !entry.Path.EndsWith(UnfinishedSuffix, StringComparison.OrdinalIgnoreCase);

    // a/b/c.das is in a and a/b, so neither can be a file as well.
    private static IEnumerable<string> FoldersOf(string path) =>
        path.Select((c, at) => (c, at)).Where(found => found.c == '/').Select(found => path[..found.at]);
}
