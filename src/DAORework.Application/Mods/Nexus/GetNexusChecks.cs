using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Mods.Nexus;

namespace DAORework.Application.Mods.Nexus;

/// <summary>Reads whether Nexus may be asked and what it said before. Asks Nexus nothing.</summary>
public sealed class GetNexusChecks(INexusCheckStore store)
{
    public Task<Result<NexusChecks>> ExecuteAsync(CancellationToken cancellationToken = default) => store.LoadAsync(cancellationToken);
}
