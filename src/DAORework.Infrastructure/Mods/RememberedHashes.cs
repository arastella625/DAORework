using System.Collections.Concurrent;
using System.IO.Abstractions;

namespace DAORework.Infrastructure.Mods;

/// <summary>
/// A file's hash, kept while its length and last-write time stay the same (ADR-0062), so reading an unchanged file again
/// costs one look at its size and time. Only for reading and planning: a check made right before a write hashes fresh.
/// </summary>
public sealed class RememberedHashes(IFileSystem fileSystem, TimeProvider clock)
{
    /// <summary>How old a file's last write must be to trust its time: a second write within one tick keeps the time.</summary>
    public static readonly TimeSpan Settled = TimeSpan.FromSeconds(2);

    private readonly ConcurrentDictionary<string, Remembered> _hashes = new(StringComparer.Ordinal);

    /// <summary>The file's lower-case hex SHA-256, read again only when its length or time changed.</summary>
    public async Task<string> HashAsync(string path, CancellationToken cancellationToken)
    {
        var before = Stamp(path);
        if (_hashes.TryGetValue(path, out var known) && known.Stamp == before)
        {
            return known.Sha256;
        }

        var sha256 = await FileHashes.ComputeAsync(fileSystem, path, cancellationToken);
        if (Stamp(path) == before && clock.GetUtcNow().UtcDateTime - before.Written >= Settled)
        {
            _hashes[path] = new Remembered(before, sha256);
        }
        else
        {
            _hashes.TryRemove(path, out _);
        }

        return sha256;
    }

    private FileStamp Stamp(string path)
    {
        var info = fileSystem.FileInfo.New(path);
        return new FileStamp(info.Length, info.LastWriteTimeUtc);
    }

    private readonly record struct FileStamp(long Length, DateTime Written);

    private sealed record Remembered(FileStamp Stamp, string Sha256);
}
