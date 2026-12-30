using System.IO.Abstractions;
using DAORework.Application.Abstractions;
using DAORework.Application.Documents;
using DAORework.Application.Mods;
using DAORework.Application.Profiles;
using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>
/// Finds the put-back that didn't finish and stands in the way of a profile's saves: its own, wherever that was, or one
/// another profile started in the same folder, as either leaves a mix of two sets of saves.
/// </summary>
public sealed class FindUnfinishedPutBack(ISavesPutBackJournalStore journals, GetProfile getProfile, IKnownFolders knownFolders, IFileSystem fileSystem)
{
    /// <param name="profileName">The profile.</param>
    /// <param name="savesFolder">The real path of its <c>Characters</c> folder.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    public async Task<UnfinishedPutBack?> ExecuteAsync(string profileName, string savesFolder, CancellationToken cancellationToken = default)
    {
        var notes = await journals.ListAsync(cancellationToken);
        if (notes.FirstOrDefault(note => note.ProfileName.Equals(profileName, StringComparison.OrdinalIgnoreCase)) is { } own)
        {
            return new UnfinishedPutBack(own.ProfileName, own.Journal, own.Journal is { } journal && !IsSame(journal.SavesFolder, savesFolder));
        }

        foreach (var note in notes)
        {
            if (await FolderOfAsync(note, cancellationToken) is { } folder && IsSame(folder, savesFolder))
            {
                return new UnfinishedPutBack(note.ProfileName, note.Journal);
            }
        }

        return null;
    }

    private static bool IsSame(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase); // Both are real paths.

    // A note that can't be made out doesn't say where it was, so it's taken to be where its profile's saves are now.
    private async Task<string?> FolderOfAsync(SavesPutBackNote note, CancellationToken cancellationToken)
    {
        if (note.Journal is { } journal)
        {
            return journal.SavesFolder;
        }

        return (await getProfile.ExecuteAsync(new GetProfileRequest(note.ProfileName), cancellationToken)).TryGetValue(out var profile, out _)
            && DocumentsDirectoryResolver.Resolve(profile, knownFolders) is var documents
            && Path.IsPathFullyQualified(documents)
                ? RealFolder.At(fileSystem, GamePaths.CharactersDirectory(documents))
                : null;
    }
}
