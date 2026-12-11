namespace DAORework.Core.Mods.Planning;

/// <summary>The option picked for one choice of a mod, kept with what is on in a documents folder (ADR-0053 §4).</summary>
/// <param name="ModId">The mod.</param>
/// <param name="Choice">The choice's key, <see cref="Library.ModChoice.Key"/>.</param>
/// <param name="Option">The picked option's folder, relative to the mod.</param>
public sealed record ModPick(string ModId, string Choice, string Option);
