namespace DAORework.Core.Mods.Library;

/// <summary>
/// Whether Windows keeps a mod's file name as it is (#347). It changes a name that ends in a dot or a space
/// (<c>sub./a.dds</c> opens <c>sub\a.dds</c>) and treats a device name such as <c>NUL</c> or <c>COM1.png</c> as a device,
/// so two names in one download could reach one file. Checked only on a download's files that DAORework will write,
/// when it is added: a mod already in the Library keeps working (<see cref="ModPath"/> still guards every path).
/// </summary>
public static class WindowsFileNames
{
    private static readonly HashSet<string> _deviceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$",
        "COM0", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9", "COM¹", "COM²", "COM³",
        "LPT0", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9", "LPT¹", "LPT²", "LPT³",
    };

    /// <summary>Whether every part of a <c>/</c>-separated path keeps its name on Windows.</summary>
    public static bool AreKept(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return path.Split('/').All(IsKept);
    }

    private static bool IsKept(string part) =>
        !part.EndsWith('.') && !part.EndsWith(' ') && !_deviceNames.Contains(part.Split('.')[0].TrimEnd(' '));
}
