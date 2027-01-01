using DAORework.Core.Common;

namespace DAORework.Core.Mods.Library;

/// <summary>
/// Which downloads are mods that run inside the game, and where their files go (ADR-0033 §1, §1a and §1b). Three shapes,
/// tried in this order: a <c>bin_ship</c> folder, plugin folders for DAO Lib, or a DLL at the archive's root or under one
/// wrapper folder. Game data outside what goes into <c>bin_ship</c> keeps a mod an override mod, so a stray DLL in a
/// texture mod is never offered. Pure.
/// </summary>
public static class GameProgramLayout
{
    private const string BinShip = GamePaths.BinShipDirectoryName;

    public static bool Matches(IReadOnlyList<string> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        if (files.Count == 0)
        {
            return false;
        }

        var root = Root(files);
        var binShip = files.Where(f => IsIn(root + BinShip + "/", f)).ToList();
        var data = files.Where(f => GameDataFiles.IsGameData(f) && !NonModFiles.Is(f)).ToList();
        if (binShip.Count > 0)
        {
            // Data in bin_ship is the program's own, as a plugin's is, but only when there is a program to read it.
            return data.Count == 0 || (data.TrueForAll(f => IsIn(root + BinShip + "/", f)) && binShip.Exists(IsDll));
        }

        return DaoLibPlugins.Find(files) is not null
            || (data.Count == 0 && files.Any(f => IsDll(f) && !f[root.Length..].Contains('/', StringComparison.Ordinal)));
    }

    /// <summary>
    /// Where each file goes. With a <c>bin_ship</c> folder, its files go to the same place in the game's; plugin folders go
    /// among DAO Lib's plugins; the rest of either stays in the library. Otherwise everything goes into <c>bin_ship</c> as packed.
    /// </summary>
    public static IReadOnlyList<GameProgramFile> Targets(IReadOnlyList<LibraryModFile> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        if (files.Count == 0)
        {
            return [];
        }

        var paths = files.Select(f => f.RelativePath).ToList();
        var root = Root(paths);
        var folder = root + BinShip + "/";
        if (paths.Exists(f => IsIn(folder, f)))
        {
            return Placed(files, f => IsIn(folder, f), folder, BinShip + "/");
        }

        return DaoLibPlugins.Find(paths) is { } plugins
            ? Placed(files, f => DaoLibPlugins.IsInside(f, plugins.Folders), plugins.Base, DaoLibPlugins.Folder)
            : Placed(files, _ => true, root, BinShip + "/");
    }

    private static List<GameProgramFile> Placed(IReadOnlyList<LibraryModFile> files, Func<string, bool> goes, string from, string to) =>
        [.. files.Where(f => goes(f.RelativePath)).Select(f => new GameProgramFile(f, to + f.RelativePath[from.Length..]))];

    private static bool IsIn(string folder, string path) => path.StartsWith(folder, StringComparison.OrdinalIgnoreCase);

    private static bool IsDll(string path) => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase);

    /// <summary>The one folder every file sits under, with its slash, or nothing. <c>bin_ship</c> is never a wrapper.</summary>
    private static string Root(IReadOnlyList<string> files)
    {
        var first = files[0].Split('/')[0];
        var wrapper = first + "/";
        return !first.Equals(BinShip, StringComparison.OrdinalIgnoreCase) && files.All(f => f.StartsWith(wrapper, StringComparison.OrdinalIgnoreCase))
            ? wrapper
            : string.Empty;
    }
}
