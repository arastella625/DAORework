using System.IO.Abstractions;
using System.Text.Json;
using DAORework.Application.Abstractions;
using DAORework.Application.Common;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Nexus;
using DAORework.Infrastructure.Mods;
using DAORework.Infrastructure.Persistence;
using DAORework.Infrastructure.Persistence.Migrations;
using Microsoft.Extensions.Options;

namespace DAORework.Infrastructure.Nexus;

/// <summary><c>nexus-checks.json</c> under app-data (ADR-0074), replaced atomically. It never holds the tester's key.</summary>
public sealed class JsonNexusCheckStore : INexusCheckStore
{
    private readonly IFileSystem _fileSystem;
    private readonly string _path;

    public JsonNexusCheckStore(IFileSystem fileSystem, IOptions<DaoReworkOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _fileSystem = fileSystem;
        _path = options.Value.NexusChecksFile;
    }

    public async Task<Result<NexusChecks>> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!_fileSystem.File.Exists(_path))
        {
            return Result.Success(new NexusChecks());
        }

        try
        {
            return Result.Success(await MigratingJsonFile.ReadAsync<NexusChecks>(_fileSystem, _path, MigrationChains.NexusChecks, cancellationToken) ?? new NexusChecks());
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException)
        {
            return Result.Failure<NexusChecks>(new Error(DiagnosticCodes.NexusChecksUnreadable, $"What Nexus said before is damaged. Delete {_path}, then try again."));
        }
    }

    public async Task SaveAsync(NexusChecks checks, CancellationToken cancellationToken = default)
    {
        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.GetDirectoryName(_path)!);
        await AtomicWrite.TextAsync(_fileSystem, _path, JsonSerializer.Serialize(checks, JsonDefaults.Options), cancellationToken);
    }
}
