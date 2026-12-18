namespace DAORework.Application.Fixes;

/// <summary>The game's program as Fixes' 4 GB card sees it: Steam's protected copy or not, and its 4 GB flag set or not.</summary>
public sealed record GameProgramState(bool SteamProtected, bool LargeAddressAware);
