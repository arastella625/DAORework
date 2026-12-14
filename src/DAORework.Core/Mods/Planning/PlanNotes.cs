using DAORework.Core.Mods.Conflicts;

namespace DAORework.Core.Mods.Planning;

/// <summary>
/// What a preview warns about (VOICE.md): the sentences of <see cref="ModActivationPlanWarnings"/> while they fit, and
/// a few grouped ones once a plan is too big for that, so a large plan reads in one screen. Identical copies of a file
/// aren't mentioned, since nothing depends on them. Every file stays in <see cref="ModActivationPlanText"/>. Pure.
/// </summary>
public static class PlanNotes
{
    private const int MaxSentences = 6;

    /// <param name="plan">The plan.</param>
    /// <param name="nameOf">How a mod is named.</param>
    public static IReadOnlyList<string> For(ModActivationPlan plan, Func<string, string> nameOf)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(nameOf);
        nameOf = ModActivationPlanWarnings.CombinedAware(nameOf);
        var differing = Touched(plan).Where(c => !c.SameContent).ToList();
        var sentences = differing.Select(c => ModActivationPlanWarnings.Shared(c, nameOf)).Concat(ModActivationPlanWarnings.Others(plan, nameOf)).ToList();
        List<string> notes = sentences.Count <= MaxSentences ? [.. sentences] : [.. SharedFileNotes.For(differing, nameOf), .. Grouped(plan, nameOf)];
        if (plan.TakenBesideOtherFiles > 0)
        {
            notes.Add(TakenBeside(plan.TakenBesideOtherFiles));
        }

        return notes;
    }

    /// <summary>
    /// The conflicts this change has a hand in (P2.6-66), since one the mods already had isn't news: turning off an 8-byte mod
    /// warned about 46 files it has nothing to do with. That is any with a mod going on or off, or a file this plan writes, as
    /// when the mod that won goes and the next one's copy takes over. A new order touches them all.
    /// </summary>
    private static IEnumerable<OverrideConflict> Touched(ModActivationPlan plan)
    {
        var changed = plan.TargetModIds.Except(plan.CurrentModIds, StringComparer.OrdinalIgnoreCase)
            .Concat(plan.CurrentModIds.Except(plan.TargetModIds, StringComparer.OrdinalIgnoreCase))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var written = plan.Operations.Select(o => Path.GetFileName(o.TargetPath)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return changed.Count == 0
            ? plan.Conflicts.BetweenMods
            : plan.Conflicts.BetweenMods.Where(c => written.Contains(c.FileName) || changed.Contains(c.Winner.ModId) || c.OtherModIds.Any(changed.Contains));
    }

    private static string TakenBeside(int count) =>
        $"{ModActivationPlanWarnings.Files(count)} being moved {Verb(count, "sits", "sit")} beside other files. If a mod DAORework doesn't look after uses {(count == 1 ? "it" : "them")}, turning this one off later takes {(count == 1 ? "it" : "them")} away from that mod too.";

    private static List<string> Grouped(ModActivationPlan plan, Func<string, string> nameOf)
    {
        var conflicts = plan.Conflicts;
        var notes = new List<string>();
        if (conflicts.UnmanagedShadows.Count > 0)
        {
            var mods = conflicts.UnmanagedShadows.Select(s => s.Managed.ModId);
            notes.Add($"{ModActivationPlanWarnings.Files(conflicts.UnmanagedShadows.Count)} from {PlanWords.Names(mods, nameOf)} {Verb(conflicts.UnmanagedShadows.Count, "shares", "share")} a name with files in the override folder that DAORework doesn't manage; the game picks one.");
        }

        if (conflicts.AddInFilesOverridden.Count > 0)
        {
            var mods = conflicts.AddInFilesOverridden.Select(a => a.Override.ModId);
            notes.Add($"{ModActivationPlanWarnings.Files(conflicts.AddInFilesOverridden.Count)} from {PlanWords.Names(mods, nameOf)} {Verb(conflicts.AddInFilesOverridden.Count, "replaces a file", "replace files")} inside add-ins.");
        }

        if (conflicts.ProgramFiles.Count > 0)
        {
            var mods = conflicts.ProgramFiles.Select(f => f.ModId).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            notes.Add($"{PlanWords.Names(mods, nameOf)} {Verb(mods.Count, "holds", "hold")} programs, which a mod like this never installs.");
        }

        notes.AddRange(Placed(plan));

        if (ModActivationPlanWarnings.Tidied(plan) is { } tidied)
        {
            notes.Add(tidied);
        }

        notes.AddRange(plan.CombineProblems);

        var restored = plan.AddInsChanges.Count(c => c.Item is not null);
        if (restored > 0)
        {
            notes.Add($"Puts {PlanWords.Count(restored, "add-in", "add-ins")} back in AddIns.xml: the purge in Vortex took {(restored == 1 ? "it" : "them")} out.");
        }

        if (plan.InstallOverrideShadows.Count > 0)
        {
            notes.Add($"{ModActivationPlanWarnings.Files(plan.InstallOverrideShadows.Count)} {Verb(plan.InstallOverrideShadows.Count, "is", "are")} also in your game folder's override, which DAORework doesn't manage; the game uses one copy.");
        }

        if (plan.InstallOverrideProblem is { } unread)
        {
            notes.Add(unread);
        }

        return notes;
    }

    /// <summary>Files DAORework placed that are gone, and those the player changed that stay as they are.</summary>
    private static List<string> Placed(ModActivationPlan plan)
    {
        var notes = new List<string>();
        if (plan.MissingRecordedFiles.Count > 0)
        {
            notes.Add(ModActivationPlanWarnings.Missing(plan.MissingRecordedFiles.Count));
        }

        if (plan.LeftAsChanged.Count > 0)
        {
            notes.Add(ModActivationPlanWarnings.LeftAsChanged(plan.LeftAsChanged.Count));
        }

        return notes;
    }

    private static string Verb(int count, string one, string many) => count == 1 ? one : many;
}
