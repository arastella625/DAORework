using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Preferences;

namespace DAORework.Application.Preferences;

/// <summary>
/// Saves whether Mods shows cards or rows (ADR-0050 §5), remembered for the player. Like <see cref="SetLook"/>, a
/// preferences file that can't be read is replaced by one that holds the choice.
/// </summary>
public sealed class SetModsAsCards(IPreferencesStore store)
{
    public async Task<Result<AppPreferences>> ExecuteAsync(bool asCards, CancellationToken cancellationToken = default)
    {
        var loaded = await store.LoadAsync(cancellationToken);
        var updated = (loaded.TryGetValue(out var preferences, out _) ? preferences : new AppPreferences()) with { ModsAsCards = asCards };
        await store.SaveAsync(updated, cancellationToken);
        return Result.Success(updated);
    }
}
