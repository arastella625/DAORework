using System.IO.Abstractions;
using DAORework.Application.Abstractions;
using DAORework.Application.Documents;
using DAORework.Application.Mods;
using DAORework.Application.Profiles;
using DAORework.Core.Common;

namespace DAORework.Application.Saves;

/// <summary>
/// Finds a profile's saves folder, and whether a put-back is unfinished there. A profile that doesn't lead to a full path
/// is refused: a relative one would read, or write, wherever DAORework was started from.
/// </summary>
public sealed class FindSavesFolder(GetProfile getProfile, IKnownFolders knownFolders, IFileSystem fileSystem, FindUnfinishedPutBack unfinished)
{
    public async Task<Result<SavesFolder>> ExecuteAsync(string profileName, CancellationToken cancellationToken = default)
    {
        if (!(await getProfile.ExecuteAsync(new GetProfileRequest(profileName), cancellationToken)).TryGetValue(out var profile, out var error))
        {
            return Result.Failure<SavesFolder>(error);
        }

        var documents = DocumentsDirectoryResolver.Resolve(profile, knownFolders);
        if (!Path.IsPathFullyQualified(documents))
        {
            return Result.Failure<SavesFolder>(PutBackErrors.NoSavesFolder);
        }

        try
        {
            var characters = GamePaths.CharactersDirectory(documents);
            var real = RealFolder.At(fileSystem, characters);
            return Result.Success(new SavesFolder(profile, characters, real, await unfinished.ExecuteAsync(profile.Name, real, cancellationToken)));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Result.Failure<SavesFolder>(PutBackErrors.CantLook(exception.Message));
        }
    }
}
