using System.Collections.Concurrent;
using System.IO.Abstractions;
using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;

namespace DAORework.Infrastructure.Mods;

/// <summary>
/// A file's hash, kept while its length and last-write time stay the same (ADR-0062), so reading an unchanged file again
/// costs one look at its size and time. Only for reading and planning: right before a change, <see cref="ReadAgainAsync"/>
/// reads every file the plan relied on and puts what it finds in place of what was kept. A hash read a moment ago and
/// never yet taken from memory isn't read twice, so a command that plans and applies at once reads each file once.
/// </summary>
public sealed class RememberedHashes(IFileSystem fileSystem, TimeProvider clock) : IFreshHashes
{
    /// <summary>How old a file's last write must be to trust its time: a second write within one tick keeps the time.</summary>
    public static readonly TimeSpan Settled = TimeSpan.FromSeconds(2);

    private readonly ConcurrentDictionary<string, Remembered> _hashes = new(StringComparer.Ordinal);

    /// <summary>The file's lower-case hex SHA-256, read again only when its length or time changed.</summary>
    public Task<string> HashAsync(string path, CancellationToken cancellationToken) => HashAsync(path, readAgain: false, cancellationToken);

    public async Task<Result<IReadOnlyDictionary<string, string>>> ReadAgainAsync(string folder, IReadOnlyList<string> relativePaths, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(relativePaths);
        var hashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var relative in relativePaths.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var path = DocumentsPaths.Resolve(fileSystem, folder, relative);
                if (fileSystem.File.Exists(path))
                {
                    hashes[relative] = await HashAsync(path, readAgain: true, cancellationToken);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Result.Failure<IReadOnlyDictionary<string, string>>(new Error(
                DiagnosticCodes.ModApplyFailed,
                $"A file in {folder} could not be read before the change: {exception.Message}",
                "Close the game and try again."));
        }

        return Result.Success<IReadOnlyDictionary<string, string>>(hashes);
    }

    private async Task<string> HashAsync(string path, bool readAgain, CancellationToken cancellationToken)
    {
        var before = Stamp(path);
        if (_hashes.TryGetValue(path, out var known) && known.Stamp == before && !(readAgain && known.Taken))
        {
            if (!readAgain && !known.Taken)
            {
                _hashes[path] = known with { Taken = true };
            }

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

    // Taken: whether the hash has been given out from memory since it was read; only then is it read again.
    private sealed record Remembered(FileStamp Stamp, string Sha256, bool Taken = false);
}
