namespace DAORework.Core.Mods.Combining;

/// <summary>
/// What a mod, or a change, adds to the character creator (ADR-0050 §4), in the words of docs/VOICE.md. Counts are never
/// guessed: without a list to count against, it only says it adds to character creation.
/// </summary>
public sealed record ChargenMorphAdds(IReadOnlyDictionary<ChargenMorphKind, int> Counts, bool Counted)
{
    private static readonly (ChargenMorphKind Kind, string One, string Many)[] _words =
    [
        (ChargenMorphKind.Hairstyle, "hairstyle", "hairstyles"),
        (ChargenMorphKind.Face, "face", "faces"),
        (ChargenMorphKind.Beard, "beard", "beards"),
        (ChargenMorphKind.Colour, "colour", "colours"),
        (ChargenMorphKind.Tattoo, "tattoo", "tattoos"),
        (ChargenMorphKind.Skin, "skin", "skins"),
    ];

    /// <summary>Gets the entries counted, in the file's order, so they can be named (ADR-0069); none when uncounted.</summary>
    public IReadOnlyList<ChargenMorphEntry> Entries { get; init; } = [];

    /// <summary>Gets a mod with a copy but nothing to count it against.</summary>
    public static ChargenMorphAdds Uncounted { get; } = new(new Dictionary<ChargenMorphKind, int>(), Counted: false);

    /// <summary>
    /// For a mod's row: <i>Adds 12 hairstyles</i>, or the two it adds most of, <i>Adds 831 hairstyles, 383 colours and
    /// more</i>, since a row is one line with its warnings at the end; null when it adds nothing new.
    /// </summary>
    public string? Adds()
    {
        if (!Counted)
        {
            return "Adds to character creation";
        }

        var named = Named(static (count, words) => $"{count} {words}", atMost: 2);
        return named is not null
            ? "Adds " + named
            : Counts.GetValueOrDefault(ChargenMorphKind.Other) > 0
                ? "Adds to character creation"
                : null;
    }

    /// <summary>After a change: <i>Character creation has 48 more hairstyles</i>; null when nothing can be said in counts.</summary>
    public string? Gained() => More("has");

    /// <summary>Before a change, in its preview: <i>Character creation will have 48 more hairstyles</i>; null when nothing can be said in counts.</summary>
    public string? WillGain() => More("will have");

    /// <summary>One kind's count in words, <i>12 hairstyles</i>, as <see cref="Adds"/> says it; null for a kind with no word.</summary>
    internal static string? CountOf(ChargenMorphKind kind, int count) =>
        _words.FirstOrDefault(w => w.Kind == kind) is { One: not null } w ? $"{count} {(count == 1 ? w.One : w.Many)}" : null;

    private string? More(string has) =>
        Counted && Named(static (count, words) => $"{count} more {words}") is { } named ? $"Character creation {has} {named}" : null;

    // The kinds with a word, as one list: "3 faces and 8 colours"; null when none was added. Over atMost, the biggest, "and more".
    private string? Named(Func<int, string, string> each, int atMost = int.MaxValue)
    {
        var added = _words.Where(w => Counts.GetValueOrDefault(w.Kind) > 0).ToList();
        var biggest = added.OrderByDescending(w => Counts[w.Kind]).Take(atMost).Select(w => w.Kind).ToHashSet();
        var named = added.Where(w => biggest.Contains(w.Kind))
            .Select(w => Counts[w.Kind] == 1 ? each(1, w.One) : each(Counts[w.Kind], w.Many))
            .ToList();
        if (added.Count > named.Count)
        {
            named.Add("more");
        }

        return named.Count switch
        {
            0 => null,
            1 => named[0],
            _ => $"{string.Join(", ", named[..^1])} and {named[^1]}",
        };
    }
}
