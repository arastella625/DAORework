namespace DAORework.Core.Mods.Combining;

/// <summary>
/// A name made easier to read by a fixed rule, with nothing guessed (ADR-0069 §2, the owner, 2026-12-19): a model or
/// texture ending is dropped, then the codes at its start from the list below and a lone <c>0</c> at its end, and
/// <c>_</c> becomes a space, so <c>hf_har_braid_long_0</c> reads <i>Braid long</i>. Words are never changed, added or
/// reordered. Pure.
/// </summary>
public static class ChargenMorphNameTidy
{
    // The race and body codes, then the part codes, that start a name in the game's own scheme. Only these, and only at
    // the start: a word that isn't one ends the dropping. "eye" is also an ordinary word, so it's a code only after a
    // race and body code: hf_eye_blue reads "Blue", and eye_of_storm "Eye of storm".
    private static readonly HashSet<string> _people = new(StringComparer.OrdinalIgnoreCase) { "hm", "hf", "em", "ef", "dm", "df", "qm", "qf" };
    private static readonly HashSet<string> _parts = new(StringComparer.OrdinalIgnoreCase) { "har", "hed", "brd", "tat", "skn" };

    private static readonly string[] _endings = [".mmh", ".msh", ".mop", ".mao", ".dds", ".tga"];

    /// <summary>The name tidied; the name as written when nothing would be left of it.</summary>
    public static string Of(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var ending = _endings.FirstOrDefault(e => name.EndsWith(e, StringComparison.OrdinalIgnoreCase));
        var stem = ending is null ? name : name[..^ending.Length];
        var words = stem.Split(['_', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var (first, afterPeople) = (0, false);
        while (first < words.Length && IsCode(words[first], afterPeople))
        {
            afterPeople |= _people.Contains(words[first]);
            first++;
        }

        if (first == words.Length)
        {
            return name;
        }

        var last = words.Length - first > 1 && words[^1] == "0" ? words.Length - 1 : words.Length;
        var tidied = string.Join(' ', words[first..last]);
        return char.ToUpperInvariant(tidied[0]) + tidied[1..];
    }

    private static bool IsCode(string word, bool afterPeople) =>
        _people.Contains(word) || _parts.Contains(word) || (afterPeople && word.Equals("eye", StringComparison.OrdinalIgnoreCase));
}
