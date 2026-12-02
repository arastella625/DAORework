namespace DAORework.Core.Mods.Library;

/// <summary>One option of a <see cref="ModChoice"/>: a folder of the mod, named as its author named it.</summary>
/// <param name="Name">Its folder below the choice's, or <see cref="ModOptions.AsItComes"/> when it is that folder.</param>
/// <param name="Folder">Its folder, relative to the mod.</param>
public sealed record ModOption(string Name, string Folder);
