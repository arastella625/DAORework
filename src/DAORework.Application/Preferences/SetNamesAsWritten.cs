using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Preferences;

namespace DAORework.Application.Preferences;

/// <summary>
/// Saves whether the names of what a mod adds show as its files write them, or tidied (ADR-0069 §2). Like
/// <see cref="SetModsAsCards"/>, it leaves a preferences file that can't be read alone, so a file held for a moment
/// keeps the look and the guide's state.
/// </summary>
public sealed class SetNamesAsWritten(IPreferencesStore store)
{
    public async Task<Result<AppPreferences>> ExecuteAsync(bool asWritten, CancellationToken cancellationToken = default)
    {
        if (!(await store.LoadAsync(cancellationToken)).TryGetValue(out var preferences, out var error))
        {
            return Result.Failure<AppPreferences>(error);
        }

        var updated = preferences with { NamesAsWritten = asWritten };
        await store.SaveAsync(updated, cancellationToken);
        return Result.Success(updated);
    }
}
