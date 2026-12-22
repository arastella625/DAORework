namespace DAORework.Core.Mods.Combining;

/// <summary>
/// A name made easier to read by a fixed rule, with nothing guessed (ADR-0069 §2, the owner, 2026-12-19): a model or
/// texture ending is dropped, then the codes at its start from the list below, and <c>_</c> becomes a space, so
/// <c>hf_har_braid_long</c> reads <i>Braid long</i>. Words are never changed, added or reordered. Pure.
/// </summary>
public static class ChargenMorphNameTidy
{
    // The race and body codes, then the part codes, that start a name in the game's own scheme. Only these, and only at
    // the start: a word that isn't one ends the dropping.
    private static readonly HashSet<string> _codes = new(StringComparer.OrdinalIgnoreCase)
    {
        "hm", "hf", "em", "ef", "dm", "df", "qm", "qf", "har", "hed", "brd", "tat", "skn", "eye",
    };

    private static readonly string[] _endings = [".mmh", ".msh", ".mop", ".mao", ".dds", ".tga"];

    /// <summary>The name tidied; the name as written when nothing would be left of it.</summary>
    public static string Of(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var ending = _endings.FirstOrDefault(e => name.EndsWith(e, StringComparison.OrdinalIgnoreCase));
        var stem = ending is null ? name : name[..^ending.Length];
        var words = stem.Split(['_', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var first = Array.FindIndex(words, w => !_codes.Contains(w));
        if (first < 0)
        {
            return name;
        }

        var tidied = string.Join(' ', words[first..]);
        return char.ToUpperInvariant(tidied[0]) + tidied[1..];
    }
}
