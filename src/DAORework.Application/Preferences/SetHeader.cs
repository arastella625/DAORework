using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Preferences;

namespace DAORework.Application.Preferences;

/// <summary>
/// Saves what is behind the header, and in whose colours (ADR-0065 §1 and §4). Like <see cref="SetMotion"/>, it leaves a
/// preferences file that can't be read alone. The player's picture is kept whatever is chosen, so it can come back.
/// </summary>
public sealed class SetHeader(IPreferencesStore store)
{
    public async Task<Result<AppPreferences>> ExecuteAsync(HeaderChoice choice, HeaderColours colours, CancellationToken cancellationToken = default)
    {
        if (!(await store.LoadAsync(cancellationToken)).TryGetValue(out var preferences, out var error))
        {
            return Result.Failure<AppPreferences>(error);
        }

        var updated = preferences with { Header = choice, HeaderColours = colours };
        await store.SaveAsync(updated, cancellationToken);
        return Result.Success(updated);
    }
}
