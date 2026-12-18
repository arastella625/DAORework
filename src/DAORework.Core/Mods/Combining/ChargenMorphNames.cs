namespace DAORework.Core.Mods.Combining;

/// <summary>
/// Every hairstyle, face and colour a mod adds, by name and who it's for (P2.11-16, ADR-0069), from the same entries
/// <see cref="ChargenMorphTally"/> counted: nothing is read again, and nothing is named that wasn't counted. Pure.
/// </summary>
public static class ChargenMorphNames
{
    /// <summary>Said for an entry with no <c>name</c>.</summary>
    public const string Unnamed = "Unnamed";

    /// <summary>Each kind it adds, in the row's order, or none when it couldn't be counted.</summary>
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
                kinds.Add(new ChargenMorphKindNames(kind, heading, Groups(entries)));
            }
        }

        return kinds;
    }

    // One name once, with every group it's under; then the names for the same people together, in the file's order.
    private static List<ChargenMorphNameGroup> Groups(List<ChargenMorphEntry> entries)
    {
        var names = entries.GroupBy(e => (e.Name ?? Unnamed).ToUpperInvariant() + "|" + ChargenMorphFor.ListOf(e), StringComparer.Ordinal)
            .Select(same => (For: ChargenMorphFor.Of([.. same]), Name: same.First().Name ?? Unnamed));
        return [.. names.GroupBy(n => n.For, StringComparer.Ordinal).Select(g => new ChargenMorphNameGroup(g.Key, [.. g.Select(n => n.Name)]))];
    }
}
