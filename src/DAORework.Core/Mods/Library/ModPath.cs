namespace DAORework.Core.Mods.Library;

/// <summary>
/// The one rule for a path inside a mod: relative, <c>/</c>-separated, no empty, <c>.</c> or <c>..</c> segment and no
/// drive. It keeps an archive entry or a library file from ever pointing outside its folder ("zip slip"). It also refuses
/// a segment Windows would change: one ending in a dot or a space (<c>sub./a.dds</c> opens <c>sub\a.dds</c>), and a
/// device name such as <c>NUL</c> or <c>COM1.png</c>, so two names in one download can't reach the same file (#347).
/// </summary>
public static class ModPath
{
    private static readonly HashSet<string> _deviceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$",
        "COM0", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9", "COM¹", "COM²", "COM³",
        "LPT0", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9", "LPT¹", "LPT²", "LPT³",
    };

    public static bool IsSafe(string? path) =>
        !string.IsNullOrWhiteSpace(path)
        && !path.Contains('\\', StringComparison.Ordinal)
        && !path.Contains(':', StringComparison.Ordinal)
        && !path.StartsWith('/')
        && path.Split('/').All(IsSafeSegment);

    private static bool IsSafeSegment(string segment) =>
        segment is not ("" or "." or "..")
        && !segment.EndsWith('.') && !segment.EndsWith(' ')
        && !_deviceNames.Contains(segment.Split('.')[0].TrimEnd(' '));
}
