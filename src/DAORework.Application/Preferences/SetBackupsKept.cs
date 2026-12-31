using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Preferences;

namespace DAORework.Application.Preferences;

/// <summary>
/// Saves how many save backups Saves keeps. Like <see cref="SetMotion"/>, it leaves a preferences file that can't be
/// read alone, so a file held for a moment keeps the look and the guide's state.
/// </summary>
public sealed class SetBackupsKept(IPreferencesStore store)
{
    public async Task<Result<AppPreferences>> ExecuteAsync(int kept, CancellationToken cancellationToken = default)
    {
        if (!(await store.LoadAsync(cancellationToken)).TryGetValue(out var preferences, out var error))
        {
            return Result.Failure<AppPreferences>(error);
        }

        var updated = preferences with { BackupsKept = kept };
        await store.SaveAsync(updated, cancellationToken);
        return Result.Success(updated);
    }
}
