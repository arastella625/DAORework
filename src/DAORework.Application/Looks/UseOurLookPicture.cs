using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Looks;

namespace DAORework.Application.Looks;

/// <summary>
/// <i>Try ours</i> (MOCK-PASSES M7): puts a picture DAORework carries behind a look, copied into the look's folder as a
/// picked one is (<see cref="SetLookBackground"/>), so it can be blended, changed and taken away the same way.
/// </summary>
public sealed class UseOurLookPicture
{
    /// <summary>What an error calls the picture, since it has no path.</summary>
    public const string Name = "DAORework's picture";

    private readonly ILookStore _looks;
    private readonly IBackgroundImageImporter _importer;

    public UseOurLookPicture(ILookStore looks, IBackgroundImageImporter importer)
    {
        _looks = looks;
        _importer = importer;
    }

    public async Task<Result<Look>> ExecuteAsync(UseOurLookPictureRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Picture);
        if (!(await _looks.LoadAsync(request.LookId, cancellationToken)).TryGetValue(out var look, out var error))
        {
            return Result.Failure<Look>(error);
        }

        if (!(await _importer.ImportAsync(request.Picture, Name, look.Id, cancellationToken)).TryGetValue(out var picture, out error))
        {
            return Result.Failure<Look>(error);
        }

        var updated = SetLookBackground.WithPicture(look, picture);
        await _looks.SaveAsync(updated, cancellationToken);
        return Result.Success(updated);
    }
}
