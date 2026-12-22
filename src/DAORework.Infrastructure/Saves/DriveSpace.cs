using System.IO.Abstractions;
using DAORework.Application.Abstractions;
using DAORework.Application.Documents;

namespace DAORework.Infrastructure.Saves;

/// <summary>The free space on the drive a folder really is on. A network folder or a drive that doesn't answer says nothing.</summary>
public sealed class DriveSpace(IFileSystem fileSystem) : IDiskSpace
{
    public long? FreeAt(string folder)
    {
        try
        {
            // Asked of a folder that exists, as on Linux another drive can start at any folder.
            var there = RealFolder.At(fileSystem, folder);
            while (!fileSystem.Directory.Exists(there) && fileSystem.Path.GetDirectoryName(there) is { } above)
            {
                there = above;
            }

            return fileSystem.DriveInfo.New(there).AvailableFreeSpace;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }
}
