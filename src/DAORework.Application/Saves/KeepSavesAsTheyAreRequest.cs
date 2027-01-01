namespace DAORework.Application.Saves;

/// <param name="ProfileName">The profile whose saves stay as they are.</param>
public sealed record KeepSavesAsTheyAreRequest(string ProfileName);
