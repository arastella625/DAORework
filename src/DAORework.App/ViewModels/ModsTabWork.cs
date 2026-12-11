namespace DAORework.App.ViewModels;

/// <summary>What the Mods tab's panels say in the window's footer while they work (P2.6-45).</summary>
internal static class ModsTabWork
{
    public static WorkingLine Line(ModsTabViewModel tab)
    {
        var line = new WorkingLine(tab.Activation.Change);
        line.Watch(tab.Library, "Reading your mods");
        line.Watch(tab.HandInstalled, "Looking at what's in your game");
        line.Watch(tab.LoadOrder, "Working out which mods win");
        line.Watch(tab.AddIns, "Comparing your add-ins");
        line.Watch(tab.Activation, "Working out the preview");
        line.Watch(tab.Programs, "Checking the mod and working out the preview");
        line.Watch(tab.HandInstalled.Adoption, "Copying to your Library and working out the preview");
        line.Watch(tab.LookFirst, "Looking at what you added");
        line.Watch(tab.Handover, "Working on your mods from Vortex");
        line.Watch(tab.KeepCopy, "Working out what to keep");
        line.Watch(tab.KeepEach, "Working out what to keep");
        line.Watch(tab.RemoveMod, "Working out what removing it does");
        line.Watch(tab.ProblemSearch, "Working out the next round");
        line.Watch(tab.LastGame, "Working out what changed");
        return line;
    }
}
