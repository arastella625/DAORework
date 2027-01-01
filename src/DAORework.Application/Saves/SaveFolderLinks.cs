using System.IO.Abstractions;

namespace DAORework.Application.Saves;

/// <summary>Finds a link between a <c>Characters</c> folder and a file in it: nothing is written through one (ADR-0068 §1).</summary>
public static class SaveFolderLinks
{
    /// <returns>The first link above the file, by its place under <paramref name="characters"/>, or null when there is none.</returns>
    public static string? OnTheWay(IFileSystem fileSystem, string characters, string path)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        var root = fileSystem.Path.GetFullPath(characters);
        for (var folder = fileSystem.Path.GetDirectoryName(path); folder?.Length > root.Length; folder = fileSystem.Path.GetDirectoryName(folder))
        {
            // LinkTarget, not the reparse-point attribute: OneDrive's own folders have that and are no links.
            if (fileSystem.DirectoryInfo.New(folder) is { Exists: true, LinkTarget: not null })
            {
                return fileSystem.Path.GetRelativePath(root, folder);
            }
        }

        return null;
    }
}
