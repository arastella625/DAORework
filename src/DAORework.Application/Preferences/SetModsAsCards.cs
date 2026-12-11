using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Preferences;

namespace DAORework.Application.Preferences;

/// <summary>
/// Saves whether Mods shows cards or rows (ADR-0050 §5), remembered for the player. Unlike <see cref="SetLook"/>, a
/// preferences file that can't be read is left alone: it may only be held for a moment, by another save or a virus
/// scanner, and replacing it would lose the look and the guide's state over a choice of layout.
/// </summary>
public sealed class SetModsAsCards(IPreferencesStore store)
{
    public async Task<Result<AppPreferences>> ExecuteAsync(bool asCards, CancellationToken cancellationToken = default)
    {
        if (!(await store.LoadAsync(cancellationToken)).TryGetValue(out var preferences, out var error))
        {
            return Result.Failure<AppPreferences>(error);
        }

        var updated = preferences with { ModsAsCards = asCards };
        await store.SaveAsync(updated, cancellationToken);
        return Result.Success(updated);
    }
}
