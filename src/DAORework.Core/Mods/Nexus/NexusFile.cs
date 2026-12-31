namespace DAORework.Core.Mods.Nexus;

/// <summary>
/// A file Nexus says it holds, read from its answer (ADR-0074). Every value is someone else's words: the names are only
/// ever shown as plain text, and the statuses only compared with the ones DAORework knows.
/// </summary>
/// <param name="GameDomain">The game's name in Nexus's addresses, such as <c>dragonage</c>.</param>
/// <param name="ModId">The number of the mod's page.</param>
/// <param name="Name">The file's name on the page.</param>
/// <param name="Version">The file's version, as its author wrote it; can be empty.</param>
/// <param name="SizeBytes">The file's size.</param>
/// <param name="UploadedAt">When it was uploaded, in Unix seconds.</param>
public sealed record NexusFile(string GameDomain, int ModId, string Name, string Version, long SizeBytes, long UploadedAt)
{
    /// <summary>Gets the virus scan's status, such as <c>VERIFIED</c>.</summary>
    public string? ScanStatus { get; init; }

    /// <summary>Gets where the file is on its page, such as <c>MAIN</c> or <c>ARCHIVED</c>.</summary>
    public string? Category { get; init; }

    /// <summary>Gets the page's own status, such as <c>published</c>.</summary>
    public string? PageStatus { get; init; }
}
