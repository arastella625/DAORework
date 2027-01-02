using System.IO.Abstractions;
using System.Security.Cryptography;
using System.Text.Json;
using DAORework.Application.Documents;
using DAORework.Core.Mods.Backups;

namespace DAORework.FaultInjection.Tests.Gate;

/// <summary>
/// What a run must leave exactly as the before- or the after-state (ADR-0014): every file under the documents and
/// install folders with its SHA-256, including any temporary file left behind, and each folder's active list.
/// </summary>
internal static class FolderState
{
    public static IReadOnlyList<string> Take(GateFolders folders)
    {
        var lines = new List<string>();
        foreach (var (label, folder) in new[] { ("documents", folders.Documents), ("install", folders.Install) })
        {
            lines.AddRange(FilesIn(folder).Select(line => $"{label}/{line}"));
            lines.Add($"{label} active: {string.Join(", ", ActiveIds(folders, folder))}");
        }

        return lines;
    }

    /// <summary>Every file in a folder with its SHA-256, in one order.</summary>
    public static IReadOnlyList<string> FilesIn(string folder) =>
        [.. Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Select(f => $"{Path.GetRelativePath(folder, f).Replace('\\', '/')}={Sha(f)}").Order(StringComparer.Ordinal)];

    public static bool HasJournal(GateFolders folders, string folder) =>
        File.Exists(Path.Combine(folders.AppData, "deployments", KeyOf(folder) + ".journal.json"));

    public static string Diff(IReadOnlyList<string> expected, IReadOnlyList<string> actual)
    {
        var missing = expected.Except(actual).Take(3).Select(l => $"missing {l}");
        var extra = actual.Except(expected).Take(3).Select(l => $"unexpected {l}");
        return string.Join("; ", missing.Concat(extra));
    }

    /// <summary>A state with some file lines from another: each replaces the line for its path, or joins its folder's lines, in <see cref="Take"/>'s order.</summary>
    public static IReadOnlyList<string> With(IReadOnlyList<string> state, IReadOnlyList<string> files)
    {
        var paths = files.Select(PathOf).ToHashSet(StringComparer.Ordinal);
        var lines = state.Where(l => !paths.Contains(PathOf(l))).Concat(files)
            .OrderBy(l => l.StartsWith("install", StringComparison.Ordinal))
            .ThenBy(l => l.Contains(" active: ", StringComparison.Ordinal))
            .ThenBy(l => l, StringComparer.Ordinal);
        return [.. lines];
    }

    // As DAORework names it (ADR-0012, amended): the temp folder itself may be behind a link, or in Windows' short form.
    private static string KeyOf(string folder) => DocumentsKey.For(RealFolder.At(new FileSystem(), folder));

    private static string PathOf(string line) => line[..Math.Max(line.LastIndexOf('='), 0)];

    private static string Sha(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)))[..16];

    private static List<string> ActiveIds(GateFolders folders, string folder)
    {
        var record = Path.Combine(folders.AppData, "deployments", KeyOf(folder) + ".json");
        if (!File.Exists(record))
        {
            return [];
        }

        using var json = JsonDocument.Parse(File.ReadAllText(record));
        var active = json.RootElement.EnumerateObject().First(p => p.Name.Equals("activeModIds", StringComparison.OrdinalIgnoreCase)).Value;
        return active.EnumerateArray().Select(e => e.GetString() ?? string.Empty).ToList();
    }
}
