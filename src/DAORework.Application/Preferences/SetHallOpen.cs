using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Preferences;

namespace DAORework.Application.Preferences;

/// <summary>
/// Saves whether the first run's Hall is open (ADR-0072 §2), so a player who quits before <i>Start the guide</i> comes
/// back to it. Like <see cref="SetMotion"/>, it leaves a preferences file that can't be read alone.
/// </summary>
public sealed class SetHallOpen(IPreferencesStore store)
{
    public async Task<Result<AppPreferences>> ExecuteAsync(bool open, CancellationToken cancellationToken = default)
    {
        if (!(await store.LoadAsync(cancellationToken)).TryGetValue(out var preferences, out var error))
        {
            return Result.Failure<AppPreferences>(error);
        }

        var updated = preferences with { HallOpen = open };
        await store.SaveAsync(updated, cancellationToken);
        return Result.Success(updated);
    }
}
