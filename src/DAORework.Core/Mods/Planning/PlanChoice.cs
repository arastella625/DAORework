using DAORework.Core.Mods.Library;

namespace DAORework.Core.Mods.Planning;

/// <summary>A choice of a mod the plan turns on, and the option picked for it, or null while none is (ADR-0053 §5).</summary>
public sealed record PlanChoice(string ModId, ModChoice Choice, string? Picked);
