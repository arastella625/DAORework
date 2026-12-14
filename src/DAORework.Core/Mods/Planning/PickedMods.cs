using DAORework.Core.Mods.Library;

namespace DAORework.Core.Mods.Planning;

/// <summary>What <see cref="ModPicks.Apply"/> found: the mods with only their picked copies, every pick to keep, and the choices to show.</summary>
public sealed record PickedMods(IReadOnlyList<LibraryMod> Mods, IReadOnlyList<ModPick> Picks, IReadOnlyList<PlanChoice> Choices);
