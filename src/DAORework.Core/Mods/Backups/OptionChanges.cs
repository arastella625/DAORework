using DAORework.Core.Mods.Planning;

namespace DAORework.Core.Mods.Backups;

/// <summary>
/// The mods whose options a change picked anew while the same mods stayed on in the same order (ADR-0053 §7). Without it
/// such a change read as "Changed no mods", though it put other files in the game. Pure.
/// </summary>
public static class OptionChanges
{
    /// <param name="before">What was deployed before the change.</param>
    /// <param name="after">What was deployed after it.</param>
    /// <returns>The mods' ids in the order they are on; none when the change turned a mod on or off or moved one.</returns>
    public static IReadOnlyList<string> Between(DeploymentRecord before, DeploymentRecord after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        return before.ActiveModIds.SequenceEqual(after.ActiveModIds, StringComparer.OrdinalIgnoreCase)
            ? [.. after.ActiveModIds.Where(id => !PicksOf(before, id).SetEquals(PicksOf(after, id)))]
            : [];
    }

    /// <summary>What the change did, such as <i>Changed the options of Ashes Robe</i>.</summary>
    public static string Describe(IReadOnlyList<string> modIds, Func<string, string> nameOf)
    {
        ArgumentNullException.ThrowIfNull(modIds);
        ArgumentNullException.ThrowIfNull(nameOf);
        return modIds is [var only] ? $"Changed the options of {nameOf(only)}" : $"Changed the options of {modIds.Count} mods";
    }

    private static HashSet<(string Choice, string Option)> PicksOf(DeploymentRecord record, string modId) =>
        [.. record.Picks.Where(p => string.Equals(p.ModId, modId, StringComparison.OrdinalIgnoreCase)).Select(p => (p.Choice, p.Option))];
}
