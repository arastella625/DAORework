using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;

namespace DAORework.Application.Tests.Fakes;

/// <summary>A disk whose folders are there but can't be listed, as one left by another account.</summary>
internal sealed class UnreadableDirectoryFileSystem : MockFileSystem
{
    public override IDirectory Directory => new Unreadable(this);

    private sealed class Unreadable(MockFileSystem disk) : MockDirectory(disk, disk.Path.GetTempPath())
    {
        public override IEnumerable<string> EnumerateFiles(string path, string searchPattern, SearchOption searchOption) =>
            throw new UnauthorizedAccessException($"Access to the path '{path}' is denied.");
    }
}
