using DAORework.Core.Mods.Nexus;

namespace DAORework.Application.Abstractions;

/// <summary>The files Nexus named or, when it asked us to slow down, how long to wait and no files.</summary>
public sealed record NexusReply(IReadOnlyList<NexusFile> Files, TimeSpan? Wait = null);
