namespace DAORework.Application.Abstractions;

/// <summary>Where a support bundle was saved, and whether that's the folder asked for (false when none was).</summary>
public sealed record SavedSupportBundle(string Path, bool InFolderAsked);
