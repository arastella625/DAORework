using DAORework.Core.Common;
using DAORework.Core.Mods.Nexus;

namespace DAORework.Application.Abstractions;

/// <summary>Keeps <see cref="NexusChecks"/> between starts.</summary>
public interface INexusCheckStore
{
    /// <returns>What was kept, an empty one when nothing was, or <c>DAO_NEXUS_CHECKS_UNREADABLE</c>.</returns>
    Task<Result<NexusChecks>> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(NexusChecks checks, CancellationToken cancellationToken = default);
}
