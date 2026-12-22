using DAORework.Application.Abstractions;
using DAORework.Application.Mods;
using DAORework.Application.Profiles;
using DAORework.Core.Common;

namespace DAORework.Application.Saves;

/// <summary>
/// Finds the saves folder a put-back would write, and whether one is unfinished there. A profile that doesn't lead to a
/// full path is refused: a relative one would write wherever DAORework was started from.
/// </summary>
public sealed class FindSavesFolder(GetProfile getProfile, IKnownFolders knownFolders, ISavesPutBackJournalStore journals)
{
    public async Task<Result<SavesFolder>> ExecuteAsync(string profileName, CancellationToken cancellationToken = default)
    {
        if (!(await getProfile.ExecuteAsync(new GetProfileRequest(profileName), cancellationToken)).TryGetValue(out var profile, out var error))
        {
            return Result.Failure<SavesFolder>(error);
        }

        var documents = DocumentsDirectoryResolver.Resolve(profile, knownFolders);
        return Path.IsPathFullyQualified(documents)
            ? Result.Success(new SavesFolder(profile, GamePaths.CharactersDirectory(documents), await journals.LoadAsync(profile.Name, cancellationToken)))
            : Result.Failure<SavesFolder>(PutBackErrors.NoSavesFolder);
    }
}
