using System.IO.Abstractions;

namespace DAORework.Application.Documents;

/// <summary>
/// The folder a path finally reaches, with every junction or symbolic link along it followed (ADR-0046). A documents
/// folder is often a junction to another drive, so what is true of the path as written may not be true of where it leads.
/// </summary>
public static class RealFolder
{
    // Enough for any real setup; a loop of links stops here instead of recursing forever.
    private const int MaxLinks = 16;

    /// <param name="fileSystem">The file system the folder is on.</param>
    /// <param name="path">A full path; it may not exist yet.</param>
    /// <exception cref="IOException">A link along it can't be read.</exception>
    public static string At(IFileSystem fileSystem, string path)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        return Follow(fileSystem, fileSystem.Path.GetFullPath(path), 0);
    }

    private static string Follow(IFileSystem fileSystem, string path, int links)
    {
        var parent = fileSystem.Path.GetDirectoryName(path);
        var real = string.IsNullOrEmpty(parent) ? path : fileSystem.Path.Combine(Follow(fileSystem, parent, links), fileSystem.Path.GetFileName(path));
        var folder = fileSystem.DirectoryInfo.New(real);

        // LinkTarget is null for a plain folder; asking a plain folder to resolve throws in some file systems.
        var target = links < MaxLinks && folder.Exists && folder.LinkTarget is not null
            ? folder.ResolveLinkTarget(returnFinalTarget: true)
            : null;
        return target is null ? real : Follow(fileSystem, fileSystem.Path.GetFullPath(target.FullName), links + 1);
    }
}
