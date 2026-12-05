namespace DAORework.Core.Mods.Library;

/// <summary>
/// A choice inside one mod (ADR-0053): folders that hold different copies of the same file names, only one of which the
/// game can use.
/// </summary>
/// <param name="Name">What the player sees: the folder its options share, or a file name when that says nothing.</param>
/// <param name="Folder">The folder its options share, relative to the mod, empty for the mod's own top.</param>
/// <param name="Options">Each folder holding a copy, by name, with <see cref="ModOptions.AsItComes"/> first.</param>
/// <param name="FileNames">The file names the pick decides, without folders.</param>
public sealed record ModChoice(string Name, string Folder, IReadOnlyList<ModOption> Options, IReadOnlyList<string> FileNames)
{
    /// <summary>Gets what a pick names the choice by: its first file name, which no other choice of the mod has, and which a library mod never changes.</summary>
    public string Key => FileNames[0];
}
