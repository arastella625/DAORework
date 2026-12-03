using System.Text;
using System.Text.RegularExpressions;

namespace DAORework.Core.Mods.Library;

/// <summary>
/// The pictures and words a mod came with (ADR-0049 §1, §3). A picture is a <c>.png</c>, <c>.jpg</c>, <c>.jpeg</c>,
/// <c>.webp</c>, <c>.gif</c> or <c>.bmp</c> file the mod kept; an add-in's files under <c>Contents/</c> are the game's,
/// so its pictures are the ones beside them. <c>.dds</c> and <c>.tga</c> are textures and never count. Words are plain
/// text: no markup, links or pictures in them are kept. Pure.
/// </summary>
public static partial class ModWords
{
    /// <summary>How long a description may be before it is cut, at a word.</summary>
    public const int MaxDescription = 400;

    private const string Contents = "Contents/";

    private static readonly string[] _pictures = [".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp"];
    private static readonly string[] _readmes = [".txt", ".md"];

    public static bool IsPicture(string relativePath) =>
        _pictures.Contains(Path.GetExtension(relativePath), StringComparer.OrdinalIgnoreCase);

    /// <summary>The mod's pictures, in the order of their paths.</summary>
    public static IReadOnlyList<string> Pictures(LibraryMod mod) => [.. Outside(mod).Where(IsPicture)];

    /// <summary>The mod's first readme, or null when it has none.</summary>
    public static string? Readme(LibraryMod mod) =>
        Outside(mod).FirstOrDefault(p => _readmes.Contains(Path.GetExtension(p), StringComparer.OrdinalIgnoreCase));

    /// <summary>A readme's first paragraph, plain and cut to about <see cref="MaxDescription"/> characters.</summary>
    public static string? FirstParagraph(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var paragraph = Blank().Split(text.Replace("\r\n", "\n", StringComparison.Ordinal))
            .Where(p => !IsHeading(p))
            .Select(Plain)
            .FirstOrDefault(p => p is not null && p.Any(char.IsLetter));
        return paragraph is null || paragraph.Length <= MaxDescription ? paragraph : Cut(paragraph);
    }

    // A readme's title is the mod's name again, not what it does.
    private static bool IsHeading(string paragraph) =>
        paragraph.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).All(line => line.StartsWith('#'));

    /// <summary>Text with Markdown and markup taken out and its spaces made single; null when nothing is left.</summary>
    public static string? Plain(string? text)
    {
        if (text is null)
        {
            return null;
        }

        var plain = Picture().Replace(text, " ");
        plain = Link().Replace(plain, "$1");
        plain = Tag().Replace(plain, " ");
        plain = Marks().Replace(plain, string.Empty);
        plain = Spaces().Replace(plain, " ").Trim();
        return plain.Length == 0 ? null : plain;
    }

    private static IEnumerable<string> Outside(LibraryMod mod) =>
        mod.Files.Select(f => f.RelativePath)
            .Where(p => mod.Kind != ModKind.AddIn || !p.StartsWith(Contents, StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.OrdinalIgnoreCase);

    private static string Cut(string paragraph)
    {
        var end = paragraph.LastIndexOf(' ', MaxDescription);
        var text = new StringBuilder(paragraph[..(end > 0 ? end : MaxDescription)].TrimEnd(',', ';', ':', '-'));
        return text.Append('…').ToString();
    }

    [GeneratedRegex(@"\n\s*\n")]
    private static partial Regex Blank();

    [GeneratedRegex(@"!\[[^\]]*\]\([^)]*\)")]
    private static partial Regex Picture();

    [GeneratedRegex(@"\[([^\]]*)\]\([^)]*\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"<[^>]+>|\[/?[a-zA-Z]+(=[^\]]*)?\]")]
    private static partial Regex Tag();

    [GeneratedRegex(@"(^|\s)#{1,6}\s|[*_`~]{1,3}|^\s*[-+>]\s", RegexOptions.Multiline)]
    private static partial Regex Marks();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
