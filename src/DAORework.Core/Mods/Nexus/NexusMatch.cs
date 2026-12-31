using System.Globalization;
using System.Text.RegularExpressions;
using DAORework.Core.Mods.Library;

namespace DAORework.Core.Mods.Nexus;

/// <summary>
/// Which of the files Nexus named is the player's download, and what that means (ADR-0074 §3 and §4). One MD5 can match
/// many files in several games, so the size and the game must fit too. Pure.
/// </summary>
public static class NexusMatch
{
    /// <summary>Dragon Age: Origins, as Nexus's addresses name it.</summary>
    public const string GameDomain = "dragonage";

    private const int MaxNameLength = 100;

    private static readonly string[] _withdrawn = ["REMOVED", "ARCHIVED"];

    public static NexusAnswer Answer(DownloadedFile download, IReadOnlyList<NexusFile> files, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(download);
        ArgumentNullException.ThrowIfNull(files);
        var match = files
            .Where(f => f.SizeBytes == download.SizeBytes && f.ModId > 0 && string.Equals(f.GameDomain, GameDomain, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(f => NamesPage(download.Name, f.ModId))
            .ThenByDescending(f => f.UploadedAt)
            .FirstOrDefault();
        return match is null
            ? new NexusAnswer(NexusAnswerKind.NoMatch, now)
            : new NexusAnswer(KindOf(match.ScanStatus), now, Label(match), match.ModId, IsWithdrawn(match));
    }

    /// <summary>The mod's page, made from its number: a link in Nexus's answer is never used.</summary>
    public static string PageLink(int modId) => string.Create(CultureInfo.InvariantCulture, $"https://www.nexusmods.com/{GameDomain}/mods/{modId}");

    private static NexusAnswerKind KindOf(string? status) => status switch
    {
        "VERIFIED" or "INTERNALLY_VERIFIED" or "MANUALLY_VERIFIED" => NexusAnswerKind.ScanPassed,
        "QUARANTINED" => NexusAnswerKind.Quarantined,
        "TOO_LARGE" => NexusAnswerKind.TooLarge,
        _ => NexusAnswerKind.NotScanned,
    };

    // An old version is still offered; a page the author has hidden isn't.
    private static bool IsWithdrawn(NexusFile file) =>
        _withdrawn.Contains(file.Category, StringComparer.Ordinal) || file.PageStatus is not (null or "published");

    // A download names its page as a number of its own: "Dog-664-1-41.zip", or "DAOLib 0.11.0 7052 0.11.0 2026-...".
    private static bool NamesPage(string fileName, int modId) =>
        Regex.IsMatch(fileName, $"(?<![0-9.]){modId.ToString(CultureInfo.InvariantCulture)}(?![0-9])", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    private static string Label(NexusFile file)
    {
        var (name, version) = (Plain(file.Name), Plain(file.Version));
        var label = version.Length == 0 || name.Contains(version, StringComparison.OrdinalIgnoreCase) ? name : $"{name} {version}";
        return label.Length <= MaxNameLength ? label : string.Concat(label.AsSpan(0, MaxNameLength).TrimEnd(), "…");
    }

    // Letters that show nothing or turn the line around could make the sentence say something else.
    private static string Plain(string text) =>
        string.Join(' ', new string([.. text.Select(c => IsHidden(c) ? ' ' : c)]).Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static bool IsHidden(char c) => char.IsWhiteSpace(c)
        || char.GetUnicodeCategory(c) is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
}
