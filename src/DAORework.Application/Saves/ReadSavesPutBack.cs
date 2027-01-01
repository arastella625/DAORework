using System.IO.Abstractions;
using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>
/// Reads a backup and the saves there now, and works out what putting it back does (ADR-0068 §1, §2). The preview, the
/// put-back and both ways out of one that stopped all start here, so they can't disagree. Only reads.
/// </summary>
public sealed class ReadSavesPutBack(ISaveBackupReader reader, IFileSystem fileSystem, IFileHasher hasher, IDiskSpace space, ISaveBackupStore store)
{
    public async Task<Result<OpenPutBack>> ExecuteAsync(SavesFolder folder, PutBackSources sources, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(sources);
        if (!(await reader.OpenAsync(folder.BackupsProfile, sources.Restore, cancellationToken)).TryGetValue(out var backup, out var error))
        {
            return Result.Failure<OpenPutBack>(error);
        }

        var ready = false;
        try
        {
            var read = await ReadAsync(folder, backup, sources, cancellationToken);
            ready = read.IsSuccess;
            return read;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Result.Failure<OpenPutBack>(PutBackErrors.Unreadable(exception.Message));
        }
        finally
        {
            if (!ready)
            {
                backup.Dispose();
            }
        }
    }

    private async Task<Result<OpenPutBack>> ReadAsync(SavesFolder folder, IOpenSaveBackup backup, PutBackSources sources, CancellationToken cancellationToken)
    {
        var today = SaveFolderFiles.In(fileSystem, folder.Characters);
        if (!(await SourceAsync(folder.BackupsProfile, backup, sources, cancellationToken)).TryGetValue(out var source, out var error))
        {
            return Result.Failure<OpenPutBack>(error);
        }

        var (saves, programs) = await SplitAsync(today, sources, cancellationToken);
        var known = await HashesAsync(folder.BackupsProfile, sources.Known, cancellationToken);
        var guard = sources.Known is null ? null : new PutBackGuard(known, sources.StartedAtUtc);
        var touched = source.Hashes.Keys.Concat(source.Added).Concat(source.Copies.Keys).Concat(known?.Keys ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!(await TodayAsync(today, touched, cancellationToken)).TryGetValue(out var now, out error))
        {
            return Result.Failure<OpenPutBack>(error);
        }

        // One that stopped has begun already, so it goes as far as it can.
        var plan = SavesPutBackPlanner.Plan(source, now, guard);
        return guard is null && InTheWay() is { } inTheWay
            ? Result.Failure<OpenPutBack>(inTheWay)
            : Result.Success(new OpenPutBack(folder, backup, plan, saves, touched));

        // With nothing to write, a full drive stops nothing.
        Error? InTheWay() => !plan.IsEmpty && !HasRoom(folder, backup, today)
            ? PutBackErrors.NoRoom
            : PutBackObstacles.In(fileSystem, folder.Characters, plan, programs);
    }

    // Only a put-back that takes a backup first needs to know: settling one that stopped takes none.
    private async Task<(List<SaveFile> Saves, List<SaveFile> Programs)> SplitAsync(List<SaveFile> today, PutBackSources sources, CancellationToken cancellationToken) =>
        sources.Known is null ? await SavesAndPrograms.SplitAsync(fileSystem, today, cancellationToken) : (today, []);

    private async Task<Result<PutBackSource>> SourceAsync(string profile, IOpenSaveBackup backup, PutBackSources sources, CancellationToken cancellationToken)
    {
        if (!(await backup.HashAsync(cancellationToken)).TryGetValue(out var hashes, out var error))
        {
            return Result.Failure<PutBackSource>(error);
        }

        var source = new PutBackSource(backup.FileName, backup.MadeAtUtc, backup.Entries, hashes);
        if (!sources.IsUndo)
        {
            return Result.Success(source);
        }

        // Settling one that stopped still puts back what it can when that backup is gone; it then deletes nothing.
        var copies = await HashesAsync(profile, backup.Manifest.PutBackFrom, cancellationToken);
        return copies is null && sources.Known is null
            ? Result.Failure<PutBackSource>(PutBackErrors.BackupRemoved)
            : Result.Success(source with { IsUndo = true, Added = backup.Manifest.Created, Copies = copies ?? source.Copies });
    }

    // Both drives have to hold both, as the two folders may be on one drive.
    private bool HasRoom(SavesFolder folder, IOpenSaveBackup backup, List<SaveFile> today)
    {
        var needed = backup.Entries.Select(e => e.SizeBytes).Concat(today.Select(f => f.SizeBytes)).Aggregate(Int128.Zero, (sum, size) => sum + size);
        return new[] { folder.Characters, store.FolderOf(folder.BackupsProfile) }.All(place => space.FreeAt(place) is not { } free || free >= needed);
    }

    private async Task<IReadOnlyDictionary<string, string>?> HashesAsync(string profile, string? fileName, CancellationToken cancellationToken)
    {
        if (fileName is null || !(await reader.OpenAsync(profile, fileName, cancellationToken)).TryGetValue(out var backup, out _))
        {
            return null;
        }

        using (backup)
        {
            return (await backup.HashAsync(cancellationToken)).TryGetValue(out var hashes, out _) ? hashes : null;
        }
    }

    // Only the files a backup has too are read in full: the rest stay as they are, whatever is in them.
    private async Task<Result<IReadOnlyList<TodaysSaveFile>>> TodayAsync(List<SaveFile> today, HashSet<string> compared, CancellationToken cancellationToken)
    {
        var files = new List<TodaysSaveFile>();
        foreach (var file in today)
        {
            var path = file.RelativePath.Replace(Path.DirectorySeparatorChar, '/');
            string? sha256 = null;
            if (compared.Contains(path) && !(await hasher.ComputeSha256Async(file.SourcePath, cancellationToken)).TryGetValue(out sha256, out var error))
            {
                return Result.Failure<IReadOnlyList<TodaysSaveFile>>(PutBackErrors.Unreadable(error.Message));
            }

            // A file copied in keeps when it was written and gets a new time it was made, so the later one says when it came.
            var written = new[] { fileSystem.File.GetLastWriteTimeUtc(file.SourcePath), fileSystem.File.GetCreationTimeUtc(file.SourcePath) }.Max();
            files.Add(new TodaysSaveFile(path, new DateTimeOffset(written, TimeSpan.Zero), sha256));
        }

        return Result.Success<IReadOnlyList<TodaysSaveFile>>(files);
    }
}
