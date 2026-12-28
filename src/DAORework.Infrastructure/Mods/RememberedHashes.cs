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
/// What is kept is saved between starts (<see cref="SavedHashes"/>), and a saved hash counts as taken from memory.
/// </summary>
public sealed class RememberedHashes(IFileSystem fileSystem, TimeProvider clock, SavedHashes saved) : IFreshHashes, IDisposable
{
    /// <summary>How old a file's last write must be to trust its time: a second write within one tick keeps the time.</summary>
    public static readonly TimeSpan Settled = TimeSpan.FromSeconds(2);

    /// <summary>How often a long read saves what it has so far, so closing DAORework part way keeps most of it.</summary>
    public static readonly TimeSpan SaveEvery = TimeSpan.FromSeconds(30);

    private readonly ConcurrentDictionary<string, Remembered> _hashes = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _file = new(1, 1); // One load or save at a time.
    private volatile bool _loaded;
    private volatile bool _unsaved;
    private DateTimeOffset _savedAt; // Read and written only while _file is held, or before the first read.

    /// <summary>
    /// The lower-case hex SHA-256 of each path under <paramref name="folder"/> that is a file, read again only when its
    /// length or time changed. A path with no file is left out; a file that can't be read throws, for the caller to report.
    /// </summary>
    public Task<IReadOnlyDictionary<string, string>> HashAllAsync(string folder, IEnumerable<string> relativePaths, CancellationToken cancellationToken) =>
        HashAllAsync(folder, relativePaths, readAgain: false, cancellationToken);

    public async Task<Result<IReadOnlyDictionary<string, string>>> ReadAgainAsync(string folder, IReadOnlyList<string> relativePaths, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(relativePaths);
        try
        {
            return Result.Success(await HashAllAsync(folder, relativePaths, readAgain: true, cancellationToken));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Result.Failure<IReadOnlyDictionary<string, string>>(new Error(
                DiagnosticCodes.ModApplyFailed,
                $"A file in {folder} could not be read before the change: {exception.Message}",
                "Close the game and try again."));
        }
    }

    public void Dispose() => _file.Dispose();

    private async Task<IReadOnlyDictionary<string, string>> HashAllAsync(string folder, IEnumerable<string> relativePaths, bool readAgain, CancellationToken cancellationToken)
    {
        await LoadOnceAsync(cancellationToken);
        var hashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var relative in relativePaths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var path = DocumentsPaths.Resolve(fileSystem, folder, relative);
            if (fileSystem.File.Exists(path))
            {
                hashes[relative] = await HashAsync(path, readAgain, cancellationToken);
                await SaveAsync(onlyWhenDue: true, cancellationToken);
            }
        }

        if (_unsaved)
        {
            ForgetGoneFiles(folder);
            await SaveAsync(onlyWhenDue: false, cancellationToken);
        }

        return hashes;
    }

    private async Task LoadOnceAsync(CancellationToken cancellationToken)
    {
        if (_loaded)
        {
            return;
        }

        await _file.WaitAsync(cancellationToken);
        try
        {
            if (_loaded)
            {
                return;
            }

            foreach (var hash in await saved.LoadAsync(cancellationToken))
            {
                // Taken: nobody watched the file while DAORework was closed, so a change reads it again first.
                _hashes[hash.Path] = new Remembered(new FileStamp(hash.Length, hash.Written), hash.Sha256, Taken: true);
            }

            _savedAt = clock.GetUtcNow();
            _loaded = true;
        }
        finally
        {
            _file.Release();
        }
    }

    private async Task SaveAsync(bool onlyWhenDue, CancellationToken cancellationToken)
    {
        if (!_unsaved || (onlyWhenDue && clock.GetUtcNow() - _savedAt < SaveEvery))
        {
            return;
        }

        await _file.WaitAsync(cancellationToken);
        try
        {
            _unsaved = false; // Before the copy is taken, so a hash read meanwhile is saved next time.
            await saved.SaveAsync([.. _hashes.Select(h => new SavedHash(h.Key, h.Value.Stamp.Length, h.Value.Stamp.Written, h.Value.Sha256))], CancellationToken.None);
            _savedAt = clock.GetUtcNow();
        }
        finally
        {
            _file.Release();
        }
    }

    // Only in the folder just read: a drive that isn't plugged in looks the same as files that are gone,
    // and so does this folder when it's the one on that drive.
    private void ForgetGoneFiles(string folder)
    {
        if (!fileSystem.Directory.Exists(folder))
        {
            return;
        }

        var root = fileSystem.Path.TrimEndingDirectorySeparator(fileSystem.Path.GetFullPath(folder)) + fileSystem.Path.DirectorySeparatorChar;
        foreach (var path in _hashes.Keys.Where(p => p.StartsWith(root, StringComparison.OrdinalIgnoreCase) && !fileSystem.File.Exists(p)))
        {
            _hashes.TryRemove(path, out _);
        }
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
            _unsaved = true;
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
