using DAORework.Application.Abstractions;
using DAORework.Core.Common;

namespace DAORework.Application.Headers;

/// <summary>Reads the player's own header as it was kept, for the window as it opens (ADR-0065).</summary>
public sealed class LoadHeader(IPreferencesStore preferences, IHeaderPictureStore pictures)
{
    /// <returns>The header, null when none was ever chosen, or why the one that was can't be shown.</returns>
    public async Task<Result<OwnHeader?>> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        if (!(await preferences.LoadAsync(cancellationToken)).TryGetValue(out var current, out var error))
        {
            return Result.Failure<OwnHeader?>(error);
        }

        if (current.HeaderName is not { } name)
        {
            return Result.Success<OwnHeader?>(null);
        }

        return (await pictures.LoadAsync(cancellationToken)).TryGetValue(out var picture, out error)
            ? Result.Success<OwnHeader?>(new OwnHeader(picture, name))
            : Result.Failure<OwnHeader?>(error);
    }
}
