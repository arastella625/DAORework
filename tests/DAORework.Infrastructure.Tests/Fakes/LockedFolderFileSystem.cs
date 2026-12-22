using System.IO.Abstractions;
using Microsoft.Win32.SafeHandles;

namespace DAORework.Infrastructure.Tests.Fakes;

/// <summary>The real file system, except that nothing can be written in <paramref name="locked"/>, as a read-only desktop.</summary>
internal sealed class LockedFolderFileSystem(string locked) : FileSystem
{
    public override IFileStreamFactory FileStream => new Streams(base.FileStream, locked);

    private sealed class Streams(IFileStreamFactory inner, string locked) : IFileStreamFactory
    {
        public IFileSystem FileSystem => inner.FileSystem;

        public FileSystemStream New(SafeFileHandle handle, FileAccess access) => inner.New(handle, access);

        public FileSystemStream New(SafeFileHandle handle, FileAccess access, int bufferSize) => inner.New(handle, access, bufferSize);

        public FileSystemStream New(SafeFileHandle handle, FileAccess access, int bufferSize, bool isAsync) => inner.New(handle, access, bufferSize, isAsync);

        public FileSystemStream New(string path, FileMode mode) => inner.New(Check(path), mode);

        public FileSystemStream New(string path, FileMode mode, FileAccess access) => inner.New(Check(path), mode, access);

        public FileSystemStream New(string path, FileMode mode, FileAccess access, FileShare share) => inner.New(Check(path), mode, access, share);

        public FileSystemStream New(string path, FileMode mode, FileAccess access, FileShare share, int bufferSize) => inner.New(Check(path), mode, access, share, bufferSize);

        public FileSystemStream New(string path, FileMode mode, FileAccess access, FileShare share, int bufferSize, bool useAsync) =>
            inner.New(Check(path), mode, access, share, bufferSize, useAsync);

        public FileSystemStream New(string path, FileMode mode, FileAccess access, FileShare share, int bufferSize, FileOptions options) =>
            inner.New(Check(path), mode, access, share, bufferSize, options);

        public FileSystemStream New(string path, FileStreamOptions options) => inner.New(Check(path), options);

        public FileSystemStream Wrap(FileStream fileStream) => inner.Wrap(fileStream);

        private string Check(string path) =>
            path.StartsWith(locked, StringComparison.OrdinalIgnoreCase) ? throw new UnauthorizedAccessException($"Access to the path '{path}' is denied.") : path;
    }
}
