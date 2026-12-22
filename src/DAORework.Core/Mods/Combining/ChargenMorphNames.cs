using System.Globalization;

namespace DAORework.Core.Mods.Combining;

/// <summary>
/// Every hairstyle, face and colour a mod adds, by name and who it's for (P2.11-16, ADR-0069), from the same entries
/// <see cref="ChargenMorphTally"/> counted: nothing is read again, and nothing is named that wasn't counted. Pure.
/// </summary>
public static class ChargenMorphNames
{
    /// <summary>Said for an entry with no <c>name</c>.</summary>
    public const string Unnamed = "Unnamed";

    /// <summary>Said on a mod's sheet when what it adds can't be named (ADR-0069 §1, the owner, 2026-12-19).</summary>
    public const string CantName = "DAORework can't name what it adds: it couldn't read your game's own list to see what's new.";

    /// <summary>The most names one group shows; the rest are said as <i>and 40 more</i> (ADR-0069 §4).</summary>
    public const int MaxShown = 200;

    /// <summary>The most characters of a name or a group shown; a longer one is cut with an ellipsis (ADR-0069 §4).</summary>
    public const int MaxLength = 80;

    /// <summary>The most groups one kind shows; the names in the rest are said as <i>And 40 more names</i> (ADR-0069 §4).</summary>
    public const int MaxGroups = 50;

    /// <summary>
    /// Each kind it adds, in <see cref="ChargenMorphKind"/>'s order (hairstyles, faces, beards, colours, tattoos,
    /// skins, others), or none when it couldn't be counted.
    /// </summary>
    public static IReadOnlyList<ChargenMorphKindNames> Of(ChargenMorphAdds? adds)
    {
        if (adds is not { Counted: true })
        {
            return [];
        }

        var kinds = new List<ChargenMorphKindNames>();
        foreach (var kind in Enum.GetValues<ChargenMorphKind>())
        {
            var entries = adds.Entries.Where(e => e.Kind == kind).ToList();
            if (entries.Count > 0 && ChargenMorphAdds.CountOf(kind, entries.Count) is { } heading)
            {
                kinds.Add(KindOf(kind, heading, entries));
            }
        }

        return kinds;
    }

    /// <summary>Why nothing is named: <see cref="CantName"/> for a mod that adds to character creation but couldn't be counted, else null.</summary>
    public static string? WhyNone(ChargenMorphAdds? adds) => adds is { Counted: false } ? CantName : null;

    /// <summary>Whether two lists say the same names in the same groups, so a row that says the same keeps its folds.</summary>
    public static bool Same(IReadOnlyList<ChargenMorphKindNames> a, IReadOnlyList<ChargenMorphKindNames> b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return a.Count == b.Count && a.Zip(b).All(k => k.First.Kind == k.Second.Kind && k.First.Heading == k.Second.Heading && k.First.More == k.Second.More
            && k.First.Groups.Count == k.Second.Groups.Count
            && k.First.Groups.Zip(k.Second.Groups).All(g => g.First.For == g.Second.For && g.First.More == g.Second.More && g.First.Names.SequenceEqual(g.Second.Names)));
    }

    /// <summary>
    /// A mod's words made safe to lay out: no invisible format or control characters, and at most
    /// <see cref="MaxLength"/> long, never cut inside a character such as an emoji.
    /// </summary>
    internal static string Shown(string text)
    {
        var plain = Plain(text);
        if (plain.Length <= MaxLength)
        {
            return plain;
        }

        var cut = char.IsHighSurrogate(plain[MaxLength - 2]) ? MaxLength - 2 : MaxLength - 1;
        return plain[..cut] + "…";
    }

    // Without invisible format characters, such as those that turn text around, or control characters, such as a line break.
    private static string Plain(string text) =>
        string.Concat(text.Where(c => char.GetUnicodeCategory(c) is not (UnicodeCategory.Format or UnicodeCategory.Control)));

    // One name once, with every group it's under; then the names for the same people together, in the file's order.
    // Entries with no name are one line that says how many there are. Past the first groups, names are only counted.
    private static ChargenMorphKindNames KindOf(ChargenMorphKind kind, string heading, List<ChargenMorphEntry> entries)
    {
        var groups = entries.GroupBy(e => (Named(e) ?? string.Empty).ToUpperInvariant() + "|" + ChargenMorphFor.ListOf(e), StringComparer.Ordinal)
            .Select(same => (For: ChargenMorphFor.Of([.. same]), Name: Named(same.First()), Entries: same.Count()))
            .GroupBy(n => n.For, StringComparer.Ordinal)
            .ToList();
        return new(kind, heading, [.. groups.Take(MaxGroups).Select(g => GroupOf(g.Key, [.. g.Select(n => (n.Name, n.Entries))]))])
        {
            More = groups.Skip(MaxGroups).Sum(g => g.Count()),
        };
    }

    // An entry's name, or null when it has none, or nothing but invisible characters and spaces.
    private static string? Named(ChargenMorphEntry entry) => entry.Name is { } name && !string.IsNullOrWhiteSpace(Plain(name)) ? name : null;

    private static ChargenMorphNameGroup GroupOf(string people, List<(string? Name, int Entries)> names)
    {
        var shown = names.Take(MaxShown).ToList();
        return new(Shown(people), [.. shown.Select(n => NameOf(n.Name, n.Entries, tidy: false))], Math.Max(0, names.Count - MaxShown))
        {
            Tidied = TidiedApart(shown),
        };
    }

    // Two names that tidy to the same words would read as one: those are shown as written.
    private static List<string> TidiedApart(List<(string? Name, int Entries)> names)
    {
        var tidied = names.Select(n => NameOf(n.Name, n.Entries, tidy: true)).ToList();
        var twice = tidied.GroupBy(t => t, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return [.. tidied.Select((t, i) => twice.Contains(t) ? NameOf(names[i].Name, names[i].Entries, tidy: false) : t)];
    }

    private static string NameOf(string? name, int entries, bool tidy)
    {
        if (name is null)
        {
            return entries == 1 ? Unnamed : $"{Unnamed} ({entries})";
        }

        return Shown(tidy ? ChargenMorphNameTidy.Of(Plain(name)) : name);
    }
}
