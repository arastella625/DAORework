using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Planning;

namespace DAORework.Application.Mods.Library;

/// <summary>What removing a mod would do, and the plan that turns it off first, if it is on.</summary>
public sealed record RemoveModPreview(RemoveModPlan Plan, ModActivationPlan? TurnOff);
