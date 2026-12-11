using DAORework.Core.Mods.Safety;

namespace DAORework.Core.Mods.Library;

/// <summary>
/// The choices inside one mod (ADR-0053): a game file name in more than one of its folders, with copies that differ, is
/// a choice, and the folders that hold copies of the same names are its options. Only files the game reads as data
/// count, so pictures, readmes and <c>chargenmorphcfg.xml</c>, whose copies are combined (ADR-0025), are never a choice.
/// Only override mods have them. Pure.
/// </summary>
public static class ModOptions
{
    /// <summary>The option in the folder a choice's options share (VOICE.md).</summary>
    public const string AsItComes = "As it comes";

    private static readonly StringComparer _names = StringComparer.OrdinalIgnoreCase;

    public static IReadOnlyList<ModChoice> Find(LibraryMod mod)
    {
        ArgumentNullException.ThrowIfNull(mod);
        if (mod.Kind != ModKind.Override)
        {
            return [];
        }

        var groups = new List<(List<string> Folders, List<string> Names)>();
        foreach (var (name, folders) in Repeated(mod))
        {
            var joined = groups.Where(g => g.Folders.Intersect(folders, _names).Any()).ToList();
            groups.RemoveAll(joined.Contains);
            groups.Add(([.. joined.SelectMany(g => g.Folders).Concat(folders).Distinct(_names)], [.. joined.SelectMany(g => g.Names).Append(name)]));
        }

        var choices = groups.Select(g => Choice(g.Folders, g.Names)).ToList();
        var shared = choices.GroupBy(c => c.Name, _names).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(_names);
        return [
            .. choices
                .Select(c => c.Name.Length == 0 || shared.Contains(c.Name) ? c with { Name = c.FileNames[0] } : c)
                .OrderBy(c => c.Name, _names)
        ];
    }

    /// <summary>What the mod's page says about its choices (ADR-0053 §8). Null when it has none.</summary>
    public static string? Note(IReadOnlyList<ModChoice> choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        return choices.Count switch
        {
            0 => null,
            1 => $"It comes with {choices[0].Options.Count} options. Turning it on asks which one you want.",
            _ => $"It comes with options: {string.Join(", ", choices.SkipLast(1).Select(Each))} and {Each(choices[^1])}. Turning it on asks which you want.",
        };

        static string Each(ModChoice choice) => $"{choice.Name} has {choice.Options.Count}";
    }

    /// <summary>Each game file name with more than one different copy, and the folders that hold one, in the mod's order.</summary>
    private static IEnumerable<(string Name, List<string> Folders)> Repeated(LibraryMod mod) =>
        mod.Files
            .Where(f => GameDataFiles.IsGameData(f.RelativePath) && !NonModFiles.Is(f.RelativePath) && !ProgramFiles.IsProgram(f))
            .GroupBy(f => FileName(f.RelativePath), _names)
            .Where(g => g.Select(f => f.Sha256).Distinct(_names).Count() > 1)
            .Select(g => (g.Key, g.Select(f => FolderOf(f.RelativePath)).Distinct(_names).ToList()))
            .Where(r => r.Item2.Count > 1);

    private static ModChoice Choice(List<string> folders, List<string> names)
    {
        var shared = SharedFolder(folders);
        var options = folders.Select(f => new ModOption(OptionName(f, shared), f)).OrderBy(o => o.Name != AsItComes).ThenBy(o => o.Name, _names).ToList();
        var name = shared.Length == 0 ? string.Empty : shared[(shared.LastIndexOf('/') + 1)..];
        return new ModChoice(name, shared, options, [.. names.Order(_names)]);
    }

    private static string OptionName(string folder, string shared) =>
        folder.Length == shared.Length ? AsItComes : folder[(shared.Length == 0 ? 0 : shared.Length + 1)..].Replace("/", " / ", StringComparison.Ordinal);

    private static string SharedFolder(List<string> folders)
    {
        var first = folders[0].Split('/', StringSplitOptions.RemoveEmptyEntries);
        var count = first.Length;
        foreach (var other in folders.Skip(1).Select(f => f.Split('/', StringSplitOptions.RemoveEmptyEntries)))
        {
            count = Math.Min(count, other.Length);
            count = Enumerable.Range(0, count).FirstOrDefault(i => !_names.Equals(first[i], other[i]), count);
        }

        return string.Join('/', first.Take(count));
    }

    private static string FileName(string path) => path[(path.LastIndexOf('/') + 1)..];

    private static string FolderOf(string path) => path.LastIndexOf('/') is var slash and >= 0 ? path[..slash] : string.Empty;
}
