using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Preferences;

namespace DAORework.Application.Preferences;

/// <summary>
/// Saves whether the window's pictures move (ADR-0057 §4). Like <see cref="SetModsAsCards"/>, it leaves a preferences
/// file that can't be read alone, so a file held for a moment keeps the look and the guide's state.
/// </summary>
public sealed class SetMotion(IPreferencesStore store)
{
    public async Task<Result<AppPreferences>> ExecuteAsync(MotionChoice choice, CancellationToken cancellationToken = default)
    {
        if (!(await store.LoadAsync(cancellationToken)).TryGetValue(out var preferences, out var error))
        {
            return Result.Failure<AppPreferences>(error);
        }

        var updated = preferences with { Motion = choice };
        await store.SaveAsync(updated, cancellationToken);
        return Result.Success(updated);
    }
}
