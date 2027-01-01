namespace DAORework.Core.Mods.Conflicts;

/// <summary>What one mod's shared files mean for it.</summary>
/// <param name="Mark">Whether its copies are used, such as <i>wins</i> or <i>loses</i>; null when that isn't known, as inside an archive.</param>
/// <param name="CouldBreakQuests">Whether a file it shares is of the kind a quest can depend on (P2.6-54), which its row says (ADR-0050 §2).</param>
public sealed record ModOverlap(string? Mark, bool CouldBreakQuests);
