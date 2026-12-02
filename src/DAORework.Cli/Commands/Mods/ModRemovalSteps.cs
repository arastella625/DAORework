using DAORework.Application.Mods.Apply;
using DAORework.Application.Mods.Library;

namespace DAORework.Cli.Commands.Mods;

/// <summary>
/// Planning, turning off and removing a mod (ADR-0039, P2.6-82), grouped so <c>mods remove</c> stays within five
/// dependencies (ENGINEERING_STANDARDS §3).
/// </summary>
public sealed record ModRemovalSteps(PlanRemoveMod Plan, RecordSwap Swap, ApplyModPlan Apply, RemoveCopies Remove);
