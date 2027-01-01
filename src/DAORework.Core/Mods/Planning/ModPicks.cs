using DAORework.Core.Mods.Library;

namespace DAORework.Core.Mods.Planning;

/// <summary>
/// Which copies of a mod with options go into the game (ADR-0053). Each choice takes the option asked for in this change,
/// else the one recorded, else, for a mod already on, the one whose copies it placed. A mod the player is turning on
/// with no pick for a choice gets none, and the plan asks. Anything else with no pick keeps today's rule, the copy listed
/// last, so an order change or a search for the problem mod never stops to ask. Picks are kept when a mod goes off, so
/// turning it on again asks nothing. Pure.
/// </summary>
public static class ModPicks
{
    private static readonly StringComparer _ids = StringComparer.OrdinalIgnoreCase;

    /// <param name="current">The record of the folder, with what is on and the picks made there.</param>
    /// <param name="mods">The mods the change leaves on, lowest priority first.</param>
    /// <param name="asked">The picks made in this change's preview.</param>
    /// <param name="turningOn">Whether the player is turning mods on, so a new mod's choices are asked for.</param>
    /// <param name="choosing">Mods already on whose choices are shown too, to change a pick (ADR-0053 §7).</param>
    public static PickedMods Apply(DeploymentRecord current, IReadOnlyList<LibraryMod> mods, IReadOnlyList<ModPick> asked, bool turningOn, IReadOnlyCollection<string>? choosing = null)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(asked);
        var picks = current.Picks.ToList();
        var choices = new List<PlanChoice>();
        var kept = new List<LibraryMod>();
        foreach (var mod in mods)
        {
            var isOn = current.ActiveModIds.Contains(mod.Id, _ids);
            var shows = (turningOn && !isOn) || Choosing(choosing, mod.Id);
            var picked = new List<(ModChoice Choice, string Option)>();
            foreach (var choice in ModOptions.Find(mod))
            {
                var option = PickFor(current, asked, mod.Id, isOn, choice);
                if (option is not null)
                {
                    picked.Add((choice, option));
                    picks.RemoveAll(p => _ids.Equals(p.ModId, mod.Id) && _ids.Equals(p.Choice, choice.Key));
                    picks.Add(new ModPick(mod.Id, choice.Key, option));
                }

                if (shows)
                {
                    choices.Add(new PlanChoice(mod.Id, choice, option));
                }
            }

            kept.Add(picked.Count == 0 ? mod : Only(mod, picked));
        }

        return new PickedMods(kept, picks, choices);
    }

    /// <summary>
    /// A choice with no pick (ADR-0053 §5). Picking clears it, so it offers no leaving out: the preview keeps <i>Apply</i>,
    /// which waits for the pick.
    /// </summary>
    public static PlanBlocker NotPicked(PlanChoice choice, IReadOnlyList<LibraryMod> mods)
    {
        ArgumentNullException.ThrowIfNull(choice);
        ArgumentNullException.ThrowIfNull(mods);
        var name = mods.FirstOrDefault(m => _ids.Equals(m.Id, choice.ModId))?.Name ?? choice.ModId;
        var options = string.Join(", ", choice.Choice.Options.Select(o => o.Name));
        return new PlanBlocker(PlanBlockerKind.OptionNotPicked, choice.ModId, $"{name} comes with options. Pick one for {choice.Choice.Name}: {options}. On the command line: --option \"{choice.ModId}:{choice.Choice.Name}=<option>\"")
        {
            ModIds = [choice.ModId],
        };
    }

    /// <summary>
    /// The mod with each picked name only in its picked folder. A name the picked folder hasn't keeps every copy, and
    /// the last wins as today (ADR-0053 §3).
    /// </summary>
    private static LibraryMod Only(LibraryMod mod, List<(ModChoice Choice, string Option)> picked)
    {
        var paths = mod.Files.Select(f => f.RelativePath).ToHashSet(_ids);
        var where = picked
            .SelectMany(p => p.Choice.FileNames.Select(name => (Name: name, Path: p.Option.Length == 0 ? name : $"{p.Option}/{name}")))
            .Where(n => paths.Contains(n.Path))
            .ToDictionary(n => n.Name, n => n.Path, _ids);
        return mod with { Files = [.. mod.Files.Where(f => !where.TryGetValue(NameOf(f.RelativePath), out var path) || _ids.Equals(f.RelativePath, path))] };
    }

    /// <summary>The option asked for, else the one recorded, else, for a mod already on, the one it placed.</summary>
    private static string? PickFor(DeploymentRecord current, IReadOnlyList<ModPick> asked, string modId, bool isOn, ModChoice choice) =>
        Valid(choice, Find(asked, modId, choice) ?? Find(current.Picks, modId, choice) ?? (isOn ? Placed(current, modId, choice) : null));

    private static bool Choosing(IReadOnlyCollection<string>? choosing, string modId) => choosing?.Contains(modId, _ids) ?? false;

    private static string? Find(IReadOnlyList<ModPick> picks, string modId, ModChoice choice) =>
        picks.LastOrDefault(p => _ids.Equals(p.ModId, modId) && _ids.Equals(p.Choice, choice.Key))?.Option;

    /// <summary>The option's folder as the mod spells it, or null when the mod has no such option.</summary>
    private static string? Valid(ModChoice choice, string? option) =>
        option is null ? null : choice.Options.FirstOrDefault(o => _ids.Equals(o.Folder, option))?.Folder;

    /// <summary>The option whose copies a mod already on placed, when they all came from one folder (ADR-0053 §6).</summary>
    private static string? Placed(DeploymentRecord current, string modId, ModChoice choice)
    {
        var prefix = $"{ModLayout.OverridePrefix}{ModLayout.OwnedOverrideFolder}/{modId}/";
        var folders = current.Files
            .Where(f => _ids.Equals(f.ModId, modId) && f.TargetPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .Select(f => f.TargetPath[prefix.Length..])
            .Where(p => choice.FileNames.Contains(NameOf(p), _ids))
            .Select(p => p.LastIndexOf('/') is var slash and >= 0 ? p[..slash] : string.Empty)
            .Distinct(_ids)
            .ToList();
        return folders.Count == 1 ? folders[0] : null;
    }

    private static string NameOf(string path) => path[(path.LastIndexOf('/') + 1)..];
}
