using DAORework.Core.Mods.Planning;

namespace DAORework.Core.Mods.Library;

/// <summary>
/// What removing one mod from the Library means (ADR-0039): it is turned off first in the selected folder, and anything that
/// would stop a copy's removal stops it too, as does being on as a mod that runs inside the game, or being part of a
/// search for the problem mod (ADR-0042), whose <i>Put everything back</i> needs it. Pure.
/// </summary>
public static class RemoveOneMod
{
    private static readonly StringComparer _ids = StringComparer.OrdinalIgnoreCase;

    /// <param name="removing">The mod to remove.</param>
    /// <param name="selectedDocuments">The documents folder it can be turned off in, if any.</param>
    /// <param name="folders">Every documents folder DAORework knows.</param>
    /// <param name="onInGameFolder">What runs inside the game and is on in the selected game folder (ADR-0033 §3).</param>
    /// <param name="inProblemSearch">What was on when the selected folder's search for the problem mod started, if one is under way.</param>
    public static RemoveModPlan Plan(
        LibraryEntry removing, string? selectedDocuments, IReadOnlyList<FolderMods> folders, IReadOnlyCollection<string> onInGameFolder, IReadOnlyCollection<string> inProblemSearch)
    {
        ArgumentNullException.ThrowIfNull(removing);
        ArgumentNullException.ThrowIfNull(folders);
        ArgumentNullException.ThrowIfNull(onInGameFolder);
        ArgumentNullException.ThrowIfNull(inProblemSearch);

        var id = removing.Mod.Id;
        var selected = folders.FirstOrDefault(f => selectedDocuments is not null && _ids.Equals(f.DocumentsDirectory, selectedDocuments));
        var problems = KeepOneCopy.Problems([removing], selected, folders);
        if (onInGameFolder.Contains(id, _ids))
        {
            problems.Add(new PlanProblem($"{ModDisplayName.For(removing.Mod.Name)} runs inside the game and is on.", "Turn it off first, then remove it."));
        }

        if (inProblemSearch.Contains(id, _ids))
        {
            problems.Add(new PlanProblem(
                $"{ModDisplayName.For(removing.Mod.Name)} is part of Find the problem mod.", "End it first: press Put everything back, or Put everything back without the mod it found."));
        }

        return new RemoveModPlan(removing)
        {
            Problems = problems,
            TurnedOffOrder = selected?.ActiveModIds.Contains(id, _ids) == true ? [.. selected.ActiveModIds.Where(m => !_ids.Equals(m, id))] : null,
        };
    }
}
