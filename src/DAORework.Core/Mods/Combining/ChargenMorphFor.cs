namespace DAORework.Core.Mods.Combining;

/// <summary>
/// Who an entry is for, from the groups above it (ADR-0069 §3): <i>Human and elf, female</i>, a colour's list first,
/// <i>Hair</i>, and <i>Anyone</i> when nothing above it says. Only the file's own words are used. Pure.
/// </summary>
internal static class ChargenMorphFor
{
    /// <summary>Said of an entry with nothing above it.</summary>
    public const string Anyone = "Anyone";

    private static readonly string[] _races = ["human", "elf", "dwarf", "qunari"];
    private static readonly string[] _bodies = ["male", "female"];
    private static readonly string[] _colourEnds = ["_colors", "_colours", "_color", "_colour"];

    /// <summary>Who the entries of one name are for, together.</summary>
    public static string Of(IReadOnlyCollection<ChargenMorphEntry> same)
    {
        var people = new List<(string Race, string Body)>();
        var others = new List<string>();

        // An entry's groups are read together, so human above female is a human female, not any human and any female.
        foreach (var group in same.Select(e => string.Join('_', e.Groups)).Where(g => g.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var words = group.Split('_', StringSplitOptions.RemoveEmptyEntries);
            var races = _races.Where(r => words.Contains(r, StringComparer.OrdinalIgnoreCase)).DefaultIfEmpty(string.Empty);
            var bodies = _bodies.Where(b => words.Contains(b, StringComparer.OrdinalIgnoreCase)).DefaultIfEmpty(string.Empty).ToList();
            var pairs = races.SelectMany(r => bodies.Select(b => (Race: r, Body: b))).Where(p => p.Race.Length + p.Body.Length > 0).ToList();
            if (pairs.Count == 0)
            {
                others.Add(group); // A group with no word for a race or body is named as written.
            }

            people.AddRange(pairs);
        }

        string?[] parts = [.. same.Select(ListOf).Distinct(StringComparer.Ordinal), .. People(people), .. others];
        var said = parts.OfType<string>().ToList();
        return said.Count == 0 ? Anyone : string.Join(" · ", said);
    }

    /// <summary>A colour's list, from its section's name without <c>_colors</c>: <i>Hair</i>; null for any other kind.</summary>
    public static string? ListOf(ChargenMorphEntry entry)
    {
        if (entry.Kind != ChargenMorphKind.Colour)
        {
            return null;
        }

        var section = entry.Section;
        var end = _colourEnds.FirstOrDefault(e => section.EndsWith(e, StringComparison.OrdinalIgnoreCase));
        var list = (end is null ? section : section[..^end.Length]).Replace('_', ' ').Trim();
        return list.Length == 0 ? null : Capitalised(list.ToLowerInvariant());
    }

    // Each race with the bodies it's for, a race in a group with no body being for any, then the races for the same
    // bodies together: "Human and elf, female", or "Human, female · Dwarf, male", never a pair the file doesn't have.
    private static IEnumerable<string> People(List<(string Race, string Body)> pairs) =>
        _races.Append(string.Empty).Where(r => pairs.Any(p => p.Race == r))
            .Select(r => (Race: r, Bodies: pairs.Contains((r, string.Empty)) ? [] : _bodies.Where(b => pairs.Contains((r, b))).ToList()))
            .GroupBy(x => (NoRace: x.Race.Length == 0, Bodies: string.Join("|", x.Bodies)))
            .Select(g => g.Key.NoRace
                ? Capitalised(And(g.First().Bodies))
                : Capitalised(And([.. g.Select(x => x.Race)]) + (g.First().Bodies.Count > 0 ? ", " + And(g.First().Bodies) : string.Empty)));

    private static string And(List<string> words) => words.Count == 1 ? words[0] : $"{string.Join(", ", words[..^1])} and {words[^1]}";

    private static string Capitalised(string text) => char.ToUpperInvariant(text[0]) + text[1..];
}
