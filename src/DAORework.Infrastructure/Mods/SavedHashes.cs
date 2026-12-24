using System.IO.Abstractions;
using System.Text.Json;
using DAORework.Application.Common;
using DAORework.Infrastructure.Persistence;
using DAORework.Infrastructure.Persistence.Migrations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DAORework.Infrastructure.Mods;

/// <summary>
/// What <see cref="RememberedHashes"/> keeps between starts, as <c>file-checks.json</c> (ADR-0062 §5). Only a shortcut: a
/// file that can't be read means every file is hashed again, and one that can't be written means the next start is slow.
/// Either is logged and stops nothing.
/// </summary>
public sealed class SavedHashes(IFileSystem fileSystem, IOptions<DaoReworkOptions> options, ILogger<SavedHashes> logger)
{
    private const int Sha256HexLength = 64;

    private readonly string _path = options.Value.FileChecksFile;

    public async Task<IReadOnlyList<SavedHash>> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!fileSystem.File.Exists(_path))
        {
            return [];
        }

        try
        {
            var saved = await MigratingJsonFile.ReadAsync<FileChecks>(fileSystem, _path, MigrationChains.FileChecks, cancellationToken);
            return saved?.Files is { } files ? [.. files.Where(IsWhole)] : [];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            logger.LogWarning(exception, "The saved file checks could not be read, so every file is read again.");
            return [];
        }
    }

    public async Task SaveAsync(IReadOnlyList<SavedHash> hashes, CancellationToken cancellationToken = default)
    {
        try
        {
            fileSystem.Directory.CreateDirectory(fileSystem.Path.GetDirectoryName(_path)!);
            await AtomicJsonFile.WriteAsync(fileSystem, _path, new FileChecks(hashes), cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "The file checks could not be saved, so the next start reads these files again.");
        }
    }

    // Edited by hand or by another tool, an entry can lack a part; without it, its file is simply read.
    private static bool IsWhole(SavedHash? hash) =>
        hash is { Path: not null, Sha256.Length: Sha256HexLength } && hash.Sha256.All(char.IsAsciiHexDigitLower);
}
