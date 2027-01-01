using System.Text.RegularExpressions;

namespace DAORework.Core.Mods.Library;

/// <summary>
/// The name in a download Nexus named since about 2026-06-11: the name, page number, version, upload time and file id,
/// so "DAOLib 0.11.0 7052 0.11.0 2026-11-10T23-35Z h5CLGYWD" reads "DAOLib 0.11.0". The version can be missing or hold
/// spaces, and a browser adds " (1)" to a second copy. Pure.
/// </summary>
public static partial class NexusFileNames
{
    private const int UsualPageDigits = 3;

    /// <returns>The name, or null when <paramref name="stem"/> doesn't end the way Nexus ends one.</returns>
    public static string? NameOf(string stem)
    {
        ArgumentNullException.ThrowIfNull(stem);
        var upload = UploadTimeAndFileId().Match(stem);
        if (!upload.Success)
        {
            return null;
        }

        // The last whole number is the page, unless the version is one too ("7052 2"), so a longer number is tried first.
        // A wrong guess here mostly leaves a number on the name; taking the first number would cut "Dragon Age 2 Hair".
        var words = stem[..upload.Index].Split(' ');
        var page = Array.FindLastIndex(words, w => w.Length >= UsualPageDigits && IsNumber(w));
        if (page < 1)
        {
            page = Array.FindLastIndex(words, IsNumber);
        }

        var name = page < 1 ? string.Empty : string.Join(' ', words[..page]).Trim();
        return name.Length == 0 ? null : name;
    }

    private static bool IsNumber(string word) => word.Length > 0 && word.All(char.IsAsciiDigit);

    [GeneratedRegex(@" [0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}-[0-9]{2}Z [0-9A-Za-z_-]+( ?\([0-9]+\))?$", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex UploadTimeAndFileId();
}
