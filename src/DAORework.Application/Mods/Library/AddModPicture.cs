using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Mods.Library;

namespace DAORework.Application.Mods.Library;

/// <summary>
/// <i>Add a picture</i> (ADR-0049 §4, P2.10-04): a copy of a picture the player picked goes into the mod's Library
/// folder and leads its pictures. Nothing reaches the game: the copy is not one of the mod's files.
/// </summary>
public sealed class AddModPicture
{
    private readonly IModPictureImporter _importer;
    private readonly ILibraryPictures _pictures;

    public AddModPicture(IModPictureImporter importer, ILibraryPictures pictures)
    {
        _importer = importer;
        _pictures = pictures;
    }

    public async Task<Result<LibraryEntry>> ExecuteAsync(string modId, string sourcePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        if (!(await _importer.ImportAsync(modId, sourcePath, cancellationToken)).TryGetValue(out var added, out var error))
        {
            return Result.Failure<LibraryEntry>(error);
        }

        // A copy left unlisted by a failed save goes with the mod, and adding the picture again lists it.
        return await _pictures.ChangeAsync(modId, pictures => PictureOrder.WithAdded(pictures, added), cancellationToken);
    }
}
