using DAORework.Core.Catalog;
using DAORework.Core.Common;

namespace DAORework.Core.Mods.Library;

/// <summary>
/// Plugins for DAO Lib (ADR-0033 §1a): it loads <c>bin_ship/daolib/plugins/&lt;name&gt;/&lt;name&gt;.dll</c> and nothing
/// loose, so a download packed as <c>&lt;name&gt;/&lt;name&gt;.dll</c> goes there with its folder. Pure.
/// </summary>
public static class DaoLibPlugins
{
    /// <summary>DAO Lib's id in the known-items catalog.</summary>
    public const string CatalogId = "dao-lib";

    /// <summary>Where DAO Lib looks for plugins, relative to the install folder.</summary>
    public const string Folder = GamePaths.BinShipDirectoryName + "/daolib/plugins/";

    private static readonly string[] _packedUnder = ["daolib/plugins/", "plugins/"];

    /// <summary>
    /// The folder a download's plugin folders sit in, with its slash (empty for the root), and the plugin folders' own
    /// paths. Null when it isn't only plugins: a DLL or game data outside them, or a DLL Windows would load as its own.
    /// </summary>
    public static (string Base, IReadOnlyList<string> Folders)? Find(IReadOnlyList<string> files)
    {
        ArgumentNullException.ThrowIfNull(files);

        // A readme beside the plugin, or what a Mac adds, says nothing about where it goes.
        var modFiles = files.Where(f => !NonModFiles.Is(f)).ToList();
        var named = modFiles.Where(IsNamedLikeItsFolder).Select(FolderOf).ToList();
        if (named.Count == 0)
        {
            return null;
        }

        // The outermost ones are the plugins; one inside another is that plugin's own file.
        var at = named.Select(FolderOf).MinBy(b => b.Length)!;
        var folders = named.Where(f => Same(FolderOf(f), at)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var stray = modFiles.Any(f => (IsDll(f) || GameDataFiles.IsGameData(f)) && !IsInside(f, folders));
        var proxy = modFiles.Any(f => ProxyDlls.Contains(FileName(f)) && folders.Contains(FolderOf(f), StringComparer.OrdinalIgnoreCase));
        return stray || proxy || !IsPluginsPlace(at, modFiles) ? null : (at, folders);
    }

    /// <summary>Whether <paramref name="path"/> is in one of <paramref name="folders"/>, as <see cref="Find"/> returns them.</summary>
    public static bool IsInside(string path, IReadOnlyList<string> folders)
    {
        ArgumentNullException.ThrowIfNull(path);
        return folders.Any(folder => path.StartsWith(folder, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Whether a mod is a plugin that needs DAO Lib from somewhere else (ADR-0033 §5a): it places a file among DAO Lib's
    /// plugins, and none by which the catalog knows DAO Lib itself.
    /// </summary>
    public static bool NeedsDaoLib(LibraryMod mod, KnownItemsCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(mod);
        ArgumentNullException.ThrowIfNull(catalog);
        if (mod.Kind != ModKind.GameProgram)
        {
            return false;
        }

        var targets = GameProgramLayout.Targets(mod.Files).Select(t => t.TargetPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var daoLib = catalog.Items.FirstOrDefault(i => Same(i.Id, CatalogId));
        return targets.Any(t => t.StartsWith(Folder, StringComparison.OrdinalIgnoreCase))
            && daoLib?.Fingerprints.Any(f => f.Kind == FingerprintKind.GameFile && targets.Contains(f.Value)) != true;
    }

    /// <summary>The root or one wrapper folder that holds everything, and <c>plugins</c> or <c>daolib/plugins</c> in either.</summary>
    private static bool IsPluginsPlace(string at, List<string> modFiles)
    {
        var packed = _packedUnder.FirstOrDefault(p => Same(at, p) || at.EndsWith("/" + p, StringComparison.OrdinalIgnoreCase));
        var wrapper = packed is null ? at : at[..^packed.Length];
        return wrapper.Count(c => c == '/') <= 1 && modFiles.TrueForAll(f => f.StartsWith(wrapper, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsNamedLikeItsFolder(string path)
    {
        var parts = path.Split('/');
        return parts.Length > 1 && Same(parts[^1], parts[^2] + ".dll");
    }

    /// <summary>An <c>.asi</c> is a DLL under another name, which another loader picks up.</summary>
    private static bool IsDll(string path) =>
        path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".asi", StringComparison.OrdinalIgnoreCase);

    private static string FileName(string path) => path[(path.LastIndexOf('/') + 1)..];

    /// <summary>The folder a file, or a folder written with its slash, is in; with its slash, or empty for the root.</summary>
    private static string FolderOf(string path)
    {
        var trimmed = path.TrimEnd('/');
        return trimmed[..(trimmed.LastIndexOf('/') + 1)];
    }

    private static bool Same(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);
}
