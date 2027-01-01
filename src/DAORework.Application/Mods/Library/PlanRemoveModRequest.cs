namespace DAORework.Application.Mods.Library;

/// <param name="ModId">The mod to remove from the Library.</param>
/// <param name="DocumentsDirectory">The selected profile's documents folder, where it can be turned off first.</param>
/// <param name="InstallDirectory">The install folder: its override for the turn-off's warnings, and its record of what runs inside the game.</param>
public sealed record PlanRemoveModRequest(string ModId, string? DocumentsDirectory, string? InstallDirectory);
