namespace DAORework.Core.Mods.Conflicts;

/// <summary>
/// What a mod's row says about the files it shares (P2.6-33): whether its copies are used, lost or both. Only copies that
/// differ count, since identical ones change nothing. A file inside an archive has no mark, as the winner isn't known. Pure.
/// </summary>
public static class ConflictMarks
{
    /// <summary>Each mod with a differing shared file, by its id, and what that means for it; a mod with none is not listed.</summary>
    /// <param name="conflicts">The override files more than one mod ships.</param>
    /// <param name="packed">The files more than one mod holds inside an archive.</param>
    public static IReadOnlyDictionary<string, ModOverlap> For(IReadOnlyList<OverrideConflict> conflicts, IReadOnlyList<PackedConflict> packed)
    {
        ArgumentNullException.ThrowIfNull(conflicts);
        ArgumentNullException.ThrowIfNull(packed);
        var differing = conflicts.Where(c => !c.SameContent).ToList();
        var wins = differing.Select(c => c.Winner.ModId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var loses = differing.SelectMany(c => c.OtherModIds).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var quests = differing.Where(c => CouldBreakQuests(c.FileName)).SelectMany(c => c.OtherModIds.Append(c.Winner.ModId))
            .Concat(packed.Where(p => CouldBreakQuests(p.FileName)).SelectMany(p => p.ModIds))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return wins.Union(loses, StringComparer.OrdinalIgnoreCase).Union(quests, StringComparer.OrdinalIgnoreCase).ToDictionary(
            id => id,
            id => new ModOverlap(Mark(wins.Contains(id), loses.Contains(id)), quests.Contains(id)),
            StringComparer.OrdinalIgnoreCase);
    }

    private static bool CouldBreakQuests(string fileName) => SharedFileRank.Of(fileName) == SharedFileImpact.CouldBreakQuests;

    private static string? Mark(bool wins, bool loses) => (wins, loses) switch
    {
        (true, true) => "wins and loses",
        (true, false) => "wins",
        (false, true) => "loses",
        _ => null,
    };
}
