using System.Xml;
using System.Xml.Linq;

namespace DAORework.Core.Mods.Combining;

/// <summary>
/// The entries one copy of <c>chargenmorphcfg.xml</c> offers, each with what it is (ADR-0050 §4). An entry is the same
/// as another when it sits under sections of the same names and <see cref="ChargenMorphXml.SameEntry"/> says so. Pure.
/// </summary>
public sealed class ChargenMorphEntries
{
    // The game's copy is 3 deep. Each entry copies the names above it, so a made-up file thousands deep would take
    // memory without end; deeper than this, a copy can't be read.
    private const int MaxDepth = 8;

    // The sections of the game's own copy, checked against the owner's game on 2026-12-11. brow_stubble_colors and
    // crew_cut_colors run alongside hair_colors, entry for entry, so a hair colour counts once, from hair_colors.
    private static readonly (string Section, ChargenMorphKind Kind)[] _kinds =
    [
        ("hairs", ChargenMorphKind.Hairstyle),
        ("heads", ChargenMorphKind.Face),
        ("beards", ChargenMorphKind.Beard),
        ("tattoos", ChargenMorphKind.Tattoo),
        ("skins", ChargenMorphKind.Skin),
        ("brow_stubble_colors", ChargenMorphKind.Other),
        ("crew_cut_colors", ChargenMorphKind.Other),
    ];

    private readonly OrderedDictionary<string, ChargenMorphEntry> _entries;

    private ChargenMorphEntries(OrderedDictionary<string, ChargenMorphEntry> entries) => _entries = entries;

    /// <summary>Gets how many entries the copy offers.</summary>
    public int Count => _entries.Count;

    /// <summary>The entries of one copy, or null when it isn't a <c>morph_config</c> the game could read.</summary>
    public static ChargenMorphEntries? Read(string xml)
    {
        ArgumentNullException.ThrowIfNull(xml);
        try
        {
            var root = ChargenMorphXml.Load(xml);
            if (root is null || !root.Name.LocalName.Equals(ChargenMorphCombiner.RootName, StringComparison.OrdinalIgnoreCase)
                || root.Descendants().Any(e => e.Ancestors().Skip(MaxDepth).Any()))
            {
                return null;
            }

            var entries = new OrderedDictionary<string, ChargenMorphEntry>(StringComparer.Ordinal);
            foreach (var section in root.Elements())
            {
                var kind = KindOf(section.Name.LocalName);
                foreach (var entry in section.DescendantsAndSelf().Where(ChargenMorphXml.IsEntry))
                {
                    entries.TryAdd(PathOf(entry) + ChargenMorphXml.Key(entry), new ChargenMorphEntry(kind, section.Name.LocalName, GroupsOf(entry), NameOf(entry)));
                }
            }

            return new ChargenMorphEntries(entries);
        }
        catch (XmlException)
        {
            return null;
        }
    }

    /// <summary>The entries every copy has, the list mods add to when the game's own copy can't be read.</summary>
    public static ChargenMorphEntries Shared(IReadOnlyCollection<ChargenMorphEntries> copies)
    {
        ArgumentNullException.ThrowIfNull(copies);
        var shared = copies.Count == 0
            ? []
            : copies.Skip(1).Aggregate(
                new OrderedDictionary<string, ChargenMorphEntry>(copies.First()._entries, StringComparer.Ordinal),
                (common, copy) => new OrderedDictionary<string, ChargenMorphEntry>(common.Where(e => copy._entries.ContainsKey(e.Key)), StringComparer.Ordinal));
        return new ChargenMorphEntries(shared);
    }

    /// <summary>The entries any of <paramref name="copies"/> offers.</summary>
    public static ChargenMorphEntries Union(IEnumerable<ChargenMorphEntries> copies)
    {
        ArgumentNullException.ThrowIfNull(copies);
        var all = new OrderedDictionary<string, ChargenMorphEntry>(StringComparer.Ordinal);
        foreach (var entry in copies.SelectMany(c => c._entries))
        {
            all.TryAdd(entry.Key, entry.Value);
        }

        return new ChargenMorphEntries(all);
    }

    /// <summary>How many of each kind this copy offers that <paramref name="baseline"/> doesn't.</summary>
    public IReadOnlyDictionary<ChargenMorphKind, int> Beyond(ChargenMorphEntries baseline) => CountByKind(EntriesBeyond(baseline));

    /// <summary>How many of each kind <paramref name="entries"/> holds.</summary>
    public static IReadOnlyDictionary<ChargenMorphKind, int> CountByKind(IEnumerable<ChargenMorphEntry> entries) =>
        entries.GroupBy(e => e.Kind).ToDictionary(g => g.Key, g => g.Count());

    /// <summary>The entries this copy offers that <paramref name="baseline"/> doesn't, in the file's order (ADR-0069).</summary>
    public IReadOnlyList<ChargenMorphEntry> EntriesBeyond(ChargenMorphEntries baseline)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        return [.. _entries.Where(e => !baseline._entries.ContainsKey(e.Key)).Select(e => e.Value)];
    }

    // A named section first, then any other colour list (hair, skin, eyes, makeup, tattoo colours), then Other.
    private static ChargenMorphKind KindOf(string section)
    {
        if (_kinds.FirstOrDefault(k => k.Section.Equals(section, StringComparison.OrdinalIgnoreCase)) is { Section: not null } known)
        {
            return known.Kind;
        }

        return section.Contains("color", StringComparison.OrdinalIgnoreCase) || section.Contains("colour", StringComparison.OrdinalIgnoreCase)
            ? ChargenMorphKind.Colour
            : ChargenMorphKind.Other;
    }

    // The groups between an entry's section and the entry, such as human_male; none for an entry right in its section.
    private static string[] GroupsOf(XElement entry) => [.. entry.Ancestors().Reverse().Skip(2).Select(a => a.Name.LocalName)];

    // Its name attribute, as written; null when it has none to show.
    private static string? NameOf(XElement entry) =>
        entry.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals("name", StringComparison.OrdinalIgnoreCase))?.Value.Trim() is { Length: > 0 } name ? name : null;

    // The sections and groups above an entry, so the same hair under human_male and elf_male is two entries.
    private static string PathOf(XElement entry) =>
        string.Concat(entry.Ancestors().Reverse().Skip(1).Select(a => a.Name.LocalName.ToUpperInvariant() + "/"));
}
