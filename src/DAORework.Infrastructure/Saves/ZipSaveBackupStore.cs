using System.IO.Abstractions;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using DAORework.Application.Abstractions;
using DAORework.Application.Common;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Profiles;
using DAORework.Core.Saves;
using DAORework.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DAORework.Infrastructure.Saves;

/// <summary>
/// Save backups as zips in <c>save-backups/{profile}</c>, named by <see cref="SaveBackupNames"/>, each with a
/// <c>manifest.json</c> listing what went in and every save's own time. Sources are opened read-only and shareable (the game may hold one);
/// the zip is built as a <c>.tmp</c>, written through to the disk itself and moved into place. Deletes are refused outside the store's own folder.
/// </summary>
public sealed class ZipSaveBackupStore : ISaveBackupStore
{
    private const string UnfinishedSuffix = ".tmp";

    // The only years a zip can write down.
    private const int FirstZipYear = 1980;
    private const int LastZipYear = 2107;

    private readonly IFileSystem _fileSystem;
    private readonly string _root;
    private readonly TimeProvider _clock;
    private readonly ILogger<ZipSaveBackupStore> _logger;

    public ZipSaveBackupStore(IFileSystem fileSystem, IOptions<DaoReworkOptions> options, TimeProvider clock, ILogger<ZipSaveBackupStore> logger)
    {
        _fileSystem = fileSystem;
        _root = options.Value.SaveBackupsDirectory;
        _clock = clock;
        _logger = logger;
    }

    public async Task<Result<SaveBackup>> CreateAsync(string profileName, IReadOnlyList<SaveFile> files, SaveBackupManifest? putBack = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(files);
        var folder = ProfileFolder(profileName);
        _fileSystem.Directory.CreateDirectory(folder);

        var now = _clock.GetUtcNow();
        var kind = putBack is null ? SaveBackupKind.Ordinary : SaveBackupKind.BeforePutBack;
        var path = _fileSystem.Path.Combine(folder, SaveBackupNames.For(now, RandomNumberGenerator.GetHexString(4, lowercase: true), kind));
        var tempPath = path + UnfinishedSuffix;
        try
        {
            RemoveUnfinished(folder);
            await WriteZipAsync(tempPath, new { putBack?.PutBackFrom, putBack?.Created, IsUndo = putBack?.IsUndo ?? false, SchemaVersion = SaveBackupManifest.CurrentSchemaVersion, ProfileName = profileName, CreatedAtUtc = now, Files = files.Select(f => new { Path = f.RelativePath, f.SizeBytes }) }, files, cancellationToken);
            _fileSystem.File.Move(tempPath, path, overwrite: false);
            return Result.Success(new SaveBackup(path, now, _fileSystem.FileInfo.New(path).Length) { Saves = files.Count(f => SaveGames.IsSave(f.RelativePath)) });
        }
        catch (IOException exception)
        {
            return Result.Failure<SaveBackup>(new Error(DiagnosticCodes.SaveBackupFailed, $"The backup could not be written: {exception.Message}", "Close the game if it is saving, then try again."));
        }
        catch (UnauthorizedAccessException exception)
        {
            return Result.Failure<SaveBackup>(new Error(DiagnosticCodes.SaveBackupFailed, $"The backup could not be written: {exception.Message}"));
        }
        finally
        {
            if (_fileSystem.File.Exists(tempPath))
            {
                _fileSystem.File.Delete(tempPath);
            }
        }
    }

    public Task<IReadOnlyList<SaveBackup>> ListAsync(string profileName, CancellationToken cancellationToken = default)
    {
        var folder = ProfileFolder(profileName);
        IReadOnlyList<SaveBackup> backups = !_fileSystem.Directory.Exists(folder)
            ? []
            : _fileSystem.Directory.EnumerateFiles(folder, "*.zip")
                .Select(path => (Path: path, Created: SaveBackupNames.MadeAt(_fileSystem.Path.GetFileName(path))))
                .Where(entry => entry.Created is not null)
                .Select(entry => new SaveBackup(entry.Path, entry.Created!.Value, _fileSystem.FileInfo.New(entry.Path).Length) { Saves = SavesIn(entry.Path) }) // Kept by the Where above.
                .OrderByDescending(b => b.CreatedAtUtc)
                .ThenByDescending(b => b.Path, StringComparer.Ordinal)
                .ToList();

        return Task.FromResult(backups);
    }

    public string FolderOf(string profileName) => ProfileFolder(profileName);

    public Task DeleteAsync(SaveBackup backup, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(backup);
        var full = _fileSystem.Path.GetFullPath(backup.Path);
        var root = _fileSystem.Path.GetFullPath(_root) + _fileSystem.Path.DirectorySeparatorChar;
        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !full.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Refusing to delete '{backup.Path}': it is not a backup in {_root}.");
        }

        _fileSystem.File.Delete(full);
        _fileSystem.File.Delete(SaveBackupNames.UndoneMark(full)); // It says nothing without its backup. Most have none.
        return Task.CompletedTask;
    }

    // When the save was last written, so putting it back can say so again. Any other year keeps the time of the backup.
    private static void SetWritten(ZipArchiveEntry entry, DateTime writtenAt)
    {
        if (writtenAt.Year is >= FirstZipYear and <= LastZipYear)
        {
            entry.LastWriteTime = writtenAt;
        }
    }

    // A backup that was being written when DAORework stopped. One another window is writing now can't be deleted, and stays.
    private void RemoveUnfinished(string folder)
    {
        foreach (var path in _fileSystem.Directory.EnumerateFiles(folder, "*" + UnfinishedSuffix)
            .Where(path => SaveBackupNames.MadeAt(_fileSystem.Path.GetFileNameWithoutExtension(path)) is not null)
            .ToList())
        {
            try
            {
                _fileSystem.File.Delete(path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // It does no harm there, and the next backup tries again.
                _logger.LogWarning(exception, "An unfinished backup couldn't be removed.");
            }
        }
    }

    // Read from the zip's own list of what's in it, so nothing is unpacked. A zip that can't be read says nothing.
    private int? SavesIn(string path)
    {
        try
        {
            using var stream = _fileSystem.FileStream.New(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
            return zip.Entries.Count(entry => SaveGames.IsSave(entry.FullName));
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private string ProfileFolder(string profileName) =>
        ProfileName.Create(profileName).TryGetValue(out var name, out var error)
            ? _fileSystem.Path.Combine(_root, name.Value)
            : throw new ArgumentException(error.Message, nameof(profileName));

    private async Task WriteZipAsync<T>(string tempPath, T manifest, IReadOnlyList<SaveFile> files, CancellationToken cancellationToken)
    {
        await using var stream = _fileSystem.FileStream.New(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            await FillAsync(zip, manifest, files, cancellationToken);
        }

        stream.Flush(flushToDisk: true); // After the zip is closed, as that writes its list of what's in it.
    }

    private async Task FillAsync<T>(ZipArchive zip, T manifest, IReadOnlyList<SaveFile> files, CancellationToken cancellationToken)
    {
        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var entry = zip.CreateEntry(SaveBackupEntryRules.FolderPrefix + file.RelativePath.Replace(_fileSystem.Path.DirectorySeparatorChar, '/'), CompressionLevel.Optimal);
            SetWritten(entry, _fileSystem.File.GetLastWriteTime(file.SourcePath));
            await using var source = _fileSystem.FileStream.New(file.SourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            await using var target = await entry.OpenAsync(cancellationToken);
            await source.CopyToAsync(target, cancellationToken);
        }

        await using var manifestStream = await zip.CreateEntry(SaveBackupEntryRules.ManifestName).OpenAsync(cancellationToken);
        await JsonSerializer.SerializeAsync(manifestStream, manifest, JsonDefaults.Options, cancellationToken);
    }
}
