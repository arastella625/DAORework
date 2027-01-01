using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Preferences;

namespace DAORework.Application.Headers;

/// <summary>Puts a picture the player chose behind the header (ADR-0065 §1), kept as a copy.</summary>
public sealed class ChooseHeader(IPreferencesStore preferences, IHeaderPictureStore pictures)
{
    public async Task<Result<OwnHeader>> ExecuteAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(sourcePath);

        // Before the picture is kept, so a preferences file that can't be read changes nothing.
        if (!(await preferences.LoadAsync(cancellationToken)).TryGetValue(out var current, out var error)
            || !(await pictures.KeepAsync(sourcePath, cancellationToken)).TryGetValue(out var picture, out error))
        {
            return Result.Failure<OwnHeader>(error);
        }

        var name = Path.GetFileName(sourcePath);
        await preferences.SaveAsync(current with { Header = HeaderChoice.Own, HeaderName = name }, cancellationToken);
        return Result.Success(new OwnHeader(picture, name));
    }
}
