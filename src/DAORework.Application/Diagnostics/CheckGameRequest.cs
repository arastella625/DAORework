namespace DAORework.Application.Diagnostics;

/// <summary>Checks the game of the profile named <paramref name="ProfileName"/>.</summary>
public sealed record CheckGameRequest(string ProfileName);
