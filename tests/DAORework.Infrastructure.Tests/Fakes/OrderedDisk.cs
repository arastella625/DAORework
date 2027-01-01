using System.IO.Abstractions;
using System.Reflection;

namespace DAORework.Infrastructure.Tests.Fakes;

/// <summary>Any file system, noting in order each file that is written through to the disk itself and each that is moved.</summary>
internal sealed class OrderedDisk : IFileSystem
{
    private readonly IFileSystem _inner;

    public OrderedDisk(IFileSystem inner)
    {
        _inner = inner;
        File = Watched(inner.File);
        FileStream = Watched(inner.FileStream);
    }

    /// <summary>Gets <c>flush a</c> and <c>move a</c>, each with the file's name.</summary>
    public List<string> Did { get; } = [];

    public IFile File { get; }

    public IFileStreamFactory FileStream { get; }

    public IDirectory Directory => _inner.Directory;

    public IDirectoryInfoFactory DirectoryInfo => _inner.DirectoryInfo;

    public IDriveInfoFactory DriveInfo => _inner.DriveInfo;

    public IFileInfoFactory FileInfo => _inner.FileInfo;

    public IFileSystemWatcherFactory FileSystemWatcher => _inner.FileSystemWatcher;

    public IFileVersionInfoFactory FileVersionInfo => _inner.FileVersionInfo;

    public IPath Path => _inner.Path;

    public IRandomAccess RandomAccess => _inner.RandomAccess;

    private T Watched<T>(T part)
        where T : class
    {
        var proxy = DispatchProxy.Create<T, OrderedDiskPart<T>>();
        ((OrderedDiskPart<T>)(object)proxy).Watch(part, Did);
        return proxy;
    }
}
