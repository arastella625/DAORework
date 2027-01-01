using DAORework.Core.Common;
using DAORework.Core.Profiles;

namespace DAORework.Core.Launching;

/// <summary>
/// Which running programs are the game or its launcher (ADR-0068 §1): the profile's own two, by file name, and the names
/// the game ships with, as it may have been started from another copy. Pure.
/// </summary>
public static class GameProcessNames
{
    private const string Extension = ".exe";
    private const int LinuxNameLength = 15; // Linux keeps no more of a program's name than this.

    /// <param name="running">The names of the programs running, with or without <c>.exe</c>.</param>
    /// <param name="profile">The profile whose game is asked about.</param>
    public static bool AnyIsTheGame(IEnumerable<string> running, RuntimeProfile profile)
    {
        ArgumentNullException.ThrowIfNull(running);
        ArgumentNullException.ThrowIfNull(profile);
        var names = new[] { profile.GameExecutablePath, profile.LauncherExecutablePath, GamePaths.GameExecutableFileName, GamePaths.LauncherExecutableFileName }
            .OfType<string>()
            .Select(path => Bare(path[(path.LastIndexOfAny(['/', '\\']) + 1)..]))
            .Where(name => name.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var cut = names.Where(name => (name + Extension).Length > LinuxNameLength).Select(name => (name + Extension)[..LinuxNameLength]).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return running.Any(name => names.Contains(Bare(name)) || cut.Contains(name));
    }

    private static string Bare(string name) => name.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) ? name[..^Extension.Length] : name;
}
