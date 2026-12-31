using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Mods.Nexus;

namespace DAORework.Application.Mods.Nexus;

/// <summary>Records the player's yes to asking Nexus, or takes it back in Settings (ADR-0074 §1).</summary>
public sealed class SetNexusAllowed
{
    private readonly INexusCheckStore _store;

    public SetNexusAllowed(INexusCheckStore store)
    {
        _store = store;
    }

    public async Task<Result<NexusChecks>> ExecuteAsync(bool allowed, CancellationToken cancellationToken = default)
    {
        if (!(await _store.LoadAsync(cancellationToken)).TryGetValue(out var checks, out var error))
        {
            return Result.Failure<NexusChecks>(error);
        }

        var changed = checks with { Allowed = allowed };
        await _store.SaveAsync(changed, cancellationToken);
        return Result.Success(changed);
    }
}
