using DAORework.Core.Fixes;
using DAORework.Core.Mods.Library;

namespace DAORework.Core.Catalog;

/// <summary>
/// What a mod needs that isn't in the game, worded for its preview (ADR-0033 §5). Only a warning: a player who sorted it
/// out some other way is never stopped. On Steam's protected executable the 4 GB patch can't go on (ADR-0023), so that
/// warning says so and stops there: it points to no replacement executable. Pure.
/// </summary>
public static class NeedsCheck
{
    /// <summary>The ids of the entries a mod needs: what the catalog says, and DAO Lib for a plugin of its (ADR-0033 §5a).</summary>
    public static IReadOnlySet<string> Needed(KnownItemsCatalog catalog, KnownItem? item, LibraryMod mod)
    {
        var needed = (item?.Needs ?? []).Select(n => n.Item).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (DaoLibPlugins.NeedsDaoLib(mod, catalog))
        {
            needed.Add(DaoLibPlugins.CatalogId);
        }

        return needed;
    }

    /// <param name="catalog">The catalog, for the needed entries' names.</param>
    /// <param name="item">The catalog's entry for the mod, or null when it doesn't know it.</param>
    /// <param name="mod">The mod in the Library.</param>
    /// <param name="missing">The ids of entries known not to be in the game. One that couldn't be checked is never in it.</param>
    /// <param name="steamProtected">Whether daorigins.exe is Steam's protected copy.</param>
    public static IReadOnlyList<string> Warnings(KnownItemsCatalog catalog, KnownItem? item, LibraryMod mod, IReadOnlySet<string> missing, bool steamProtected)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(mod);
        ArgumentNullException.ThrowIfNull(missing);

        // A plugin says it its own way, once, even when the catalog lists the same need.
        var plugin = missing.Contains(DaoLibPlugins.CatalogId) && DaoLibPlugins.NeedsDaoLib(mod, catalog);
        IEnumerable<string> first = plugin ? [$"{mod.Name} is a plugin for DAO Lib, which isn't in your game, so it won't do anything yet. Turn on DAO Lib first."] : [];
        return [
            .. first,
            .. (item?.Needs ?? [])
                .Where(need => missing.Contains(need.Item) && !(plugin && need.Item.Equals(DaoLibPlugins.CatalogId, StringComparison.OrdinalIgnoreCase)))
                .Select(need => Warning(mod.Name, need.Item, catalog.Items.FirstOrDefault(i => i.Id.Equals(need.Item, StringComparison.OrdinalIgnoreCase)), steamProtected))
        ];
    }

    /// <summary>Said instead when the game couldn't be checked: the preview still goes ahead, since a need is only a warning.</summary>
    public static string NotChecked(string modName, string reason) => $"Couldn't check what {modName} needs: {reason}";

    private static string Warning(string modName, string id, KnownItem? needed, bool steamProtected)
    {
        if (!id.Equals(FixIds.LargeAddressAware, StringComparison.OrdinalIgnoreCase))
        {
            var then = needed?.Kind == KnownItemKind.Fix ? "Apply it first on the Fixes tab." : "Turn it on first.";
            return $"{modName} needs {needed?.Name ?? id}, its author says, and it isn't in your game. {then}";
        }

        return steamProtected
            ? $"{modName} needs the 4 GB patch, its author says, and may crash without it. Your daorigins.exe is Steam's protected copy, which can't take the patch."
            : $"{modName} needs the 4 GB patch, its author says. Apply it first on the Fixes tab (fixes apply laa).";
    }
}
