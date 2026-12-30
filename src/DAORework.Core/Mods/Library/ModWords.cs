using System.Text;
using System.Text.RegularExpressions;

namespace DAORework.Core.Mods.Library;

/// <summary>
/// The pictures and words a mod came with (ADR-0049 §1, §3). A picture is a <c>.png</c>, <c>.jpg</c>, <c>.jpeg</c>,
/// <c>.webp</c>, <c>.gif</c> or <c>.bmp</c> file the mod kept; an add-in's files under <c>Contents/</c> are the game's,
/// so its pictures are the ones beside them. <c>.dds</c> and <c>.tga</c> are textures and never count, nor does a
/// texture saved as a picture (<see cref="TextureDumps"/>). Words are plain text: no markup, links or pictures in them
/// are kept. Pure.
/// </summary>
public static partial class ModWords
{
    /// <summary>How long a description may be before it is cut, at a word.</summary>
    public const int MaxDescription = 400;

    /// <summary>How much of a text the rules read: far more than a page shows, and short enough that hostile text stays quick.</summary>
    public const int MaxRead = 16 * 1024;

    private const string Contents = "Contents/";

    private static readonly string[] _pictures = [".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp"];
    private static readonly string[] _readmes = [".txt", ".md"];

    /// <summary>Gets the extensions a picture may have, as <c>.png</c>.</summary>
    public static IReadOnlyList<string> PictureExtensions => _pictures;

    /// <summary>Whether <paramref name="relativePath"/> is a picture to show, and not a texture saved as one.</summary>
    public static bool IsPicture(string relativePath) =>
        _pictures.Contains(Path.GetExtension(relativePath), StringComparer.OrdinalIgnoreCase) && !TextureDumps.Is(relativePath);

    /// <summary>Whether <paramref name="relativePath"/> is a <c>.txt</c> or <c>.md</c> file, which may be a readme.</summary>
    public static bool IsReadme(string relativePath) =>
        _readmes.Contains(Path.GetExtension(relativePath), StringComparer.OrdinalIgnoreCase);

    /// <summary>The mod's pictures, in the order of their paths.</summary>
    public static IReadOnlyList<string> Pictures(LibraryMod mod) => [.. Outside(mod).Where(IsPicture)];

    /// <summary>The mod's readme: one named like a readme or description first, then its first text file; null when it has none.</summary>
    public static string? Readme(LibraryMod mod)
    {
        ArgumentNullException.ThrowIfNull(mod);
        return Readme(Outside(mod));
    }

    /// <summary>Of <paramref name="relativePaths"/>, one named like a readme or description first, then the first text file; null when there is none.</summary>
    public static string? Readme(IEnumerable<string> relativePaths)
    {
        var texts = relativePaths.Where(IsReadme).ToList();
        return texts.FirstOrDefault(p => ReadmeName().IsMatch(Path.GetFileNameWithoutExtension(p))) ?? texts.FirstOrDefault();
    }

    /// <summary>A readme's first paragraph that isn't about installing the mod, plain and cut to about <see cref="MaxDescription"/> characters.</summary>
    public static string? FirstParagraph(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var paragraph = Blank().Split(text.Replace("\r\n", "\n", StringComparison.Ordinal))
            .Where(p => !IsHeading(p))
            .Select(Plain)
            .FirstOrDefault(p => p is not null && p.Any(char.IsLetter) && !IsInstallNote(p));
        return paragraph is null || paragraph.Length <= MaxDescription ? paragraph : Cut(paragraph);
    }

    /// <summary>Whether <paramref name="paragraph"/>, as plain text, says how to put the mod in or take it out, not what it is: DAORework does that.</summary>
    public static bool IsInstallNote(string paragraph) => InstallHeading().IsMatch(paragraph) || InstallStep().IsMatch(paragraph);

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

        var plain = Picture().Replace(text.Length > MaxRead ? text[..MaxRead] : text, " ");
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

    [GeneratedRegex(@"!\[[^\]]*\]\([^)]*\)|\[img[^\]]*\][^\[]*\[/img\]", RegexOptions.IgnoreCase)]
    private static partial Regex Picture();

    [GeneratedRegex(@"\[([^\]]*)\]\([^)]*\)")]
    private static partial Regex Link();

    // Only BBCode's own tags, so a name such as "[EN]" stays.
    [GeneratedRegex(@"<[^>]+>|\[/?(b|i|u|s|url|color|size|font|center|left|right|quote|code|list|spoiler|youtube|line|heading|\*)(=[^\]]*)?\]", RegexOptions.IgnoreCase)]
    private static partial Regex Tag();

    // Emphasis only where it opens or closes a word, so "Some_Modder" and "hair_long_01.mmh" keep theirs.
    [GeneratedRegex(@"(^|\s)#{1,6}\s|(?<!\w)[*_`~]{1,3}(?=\S)|(?<=\S)[*_`~]{1,3}(?!\w)|^\s*[-+>]\s", RegexOptions.Multiline)]
    private static partial Regex Marks();

    [GeneratedRegex(@"^(read[ _-]?me|description)", RegexOptions.IgnoreCase)]
    private static partial Regex ReadmeName();

    // "Installs a new quest" is what a mod does, so only the noun and the order count. "Install this mod to get longer
    // hair" is what it does too, unless it names where the files go.
    [GeneratedRegex(@"^\W*(?!install\b(?![^.]*\b(folders?|directory|override)\b)[^.:]{0,60}?\bto (get|have|give|add|make|see|play|change|replace|fix)\b)(how to |to )?(un)?install(ation|ing)?\b", RegexOptions.IgnoreCase)]
    private static partial Regex InstallHeading();

    [GeneratedRegex(@"^\W*(simply |just )?(drag|drop|extract|unzip|unpack|unrar|place|put|copy|move|remove|delete)\b.*\b(folders?|directory|override)\b", RegexOptions.IgnoreCase)]
    private static partial Regex InstallStep();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
