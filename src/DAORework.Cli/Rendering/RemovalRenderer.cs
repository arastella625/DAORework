using DAORework.Application.Mods.Library;
using DAORework.Core.Common;
using DAORework.Core.Mods.Library;
using Spectre.Console;

namespace DAORework.Cli.Rendering;

/// <summary>What <c>mods remove</c> says before and after (ADR-0039, P2.6-82): the window's preview, as plain lines.</summary>
public sealed class RemovalRenderer
{
    private readonly IAnsiConsole _console;

    public RemovalRenderer(IAnsiConsole console)
    {
        _console = console;
    }

    /// <summary>What goes and what stops it. The turn-off, when there is one, is rendered after this as any plan is.</summary>
    public void RenderPreview(RemoveModPreview preview, bool recycled)
    {
        ArgumentNullException.ThrowIfNull(preview);
        var plan = preview.Plan;
        var entry = plan.Removing;
        _console.WriteLine($"Remove {Name(plan)} ({entry.Mod.Id}) from the library: {new ByteSize(entry.SizeBytes)}, added from {entry.SourceName}.");
        _console.WriteLine(recycled
            ? "It goes to the Recycle Bin, and the space comes back when you empty it."
            : "There is no Recycle Bin here, so removing it can't be undone.");
        _console.WriteLine("mods rollback can't go back to a change it was part of until it is back in the library, or you import the same download again.");
        if (plan.Problems.Count > 0)
        {
            _console.WriteLine("Blocked; nothing will be changed:");
            foreach (var problem in plan.Problems)
            {
                _console.WriteLine($"  x {problem.Title} {problem.WhatToDo}");
            }
        }
        else if (preview.TurnOff is not null)
        {
            _console.WriteLine("It's on, so it's turned off first:");
        }
    }

    public void RenderRemoved(RemoveModPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        _console.WriteLine($"Removed {Name(plan)} from the library.");
    }

    private static string Name(RemoveModPlan plan) => ModDisplayName.For(plan.Removing.Mod.Name);
}
