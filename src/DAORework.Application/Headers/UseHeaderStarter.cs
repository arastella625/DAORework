using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Preferences;

namespace DAORework.Application.Headers;

/// <summary><i>Try it</i> (ADR-0065 §7): puts the header DAORework carries behind the header, kept as a chosen one is.</summary>
public sealed class UseHeaderStarter(IPreferencesStore preferences, IHeaderPictureStore pictures)
{
    public async Task<Result<OwnHeader>> ExecuteAsync(HeaderStarter starter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(starter);
        if (!(await preferences.LoadAsync(cancellationToken)).TryGetValue(out var current, out var error)
            || !(await pictures.KeepAsync(starter.Picture, cancellationToken)).TryGetValue(out var picture, out error))
        {
            return Result.Failure<OwnHeader>(error);
        }

        await preferences.SaveAsync(current with { Header = HeaderChoice.Own, HeaderName = starter.Name }, cancellationToken);
        return Result.Success(new OwnHeader(picture, starter.Name));
    }
}
