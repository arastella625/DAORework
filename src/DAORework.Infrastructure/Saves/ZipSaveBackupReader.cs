using System.IO.Abstractions;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Saves;
using DAORework.Infrastructure.Persistence;
using DAORework.Infrastructure.Persistence.Migrations;

namespace DAORework.Infrastructure.Saves;

/// <summary>
/// Opens a backup zip to put it back (ADR-0068 §1, §4). A player may drop any zip into the folder of backups, so its
/// name, its entries and its manifest are checked before anything else sees them, and it stays open, unchangeable, until
/// the put-back is done with it.
/// </summary>
public sealed class ZipSaveBackupReader(IFileSystem fileSystem, ISaveBackupStore store) : ISaveBackupReader
{
    private const int MaxManifestBytes = 16 * 1024 * 1024; // One line per save file: far more than any player has.

    private static readonly JsonNodeOptions _nodes = new() { PropertyNameCaseInsensitive = true };
    private static readonly JsonDocumentOptions _document = new() { AllowDuplicateProperties = false };

    public async Task<Result<IOpenSaveBackup>> OpenAsync(string profileName, string fileName, CancellationToken cancellationToken = default)
    {
        if (SaveBackupNames.MadeAt(fileName) is not { } madeAt)
        {
            return Missing();
        }

        var path = fileSystem.Path.Combine(store.FolderOf(profileName), fileName);
        if (!fileSystem.File.Exists(path))
        {
            return Missing();
        }

        ZipArchive? zip = null;
        try
        {
            zip = new ZipArchive(fileSystem.FileStream.New(path, FileMode.Open, FileAccess.Read, FileShare.Read), ZipArchiveMode.Read);
            var checkedEntries = SaveBackupEntryRules.Check([.. zip.Entries.Select(e => new SaveBackupEntry(e.FullName, e.Length, e.LastWriteTime))]);
            if (!checkedEntries.TryGetValue(out var entries, out var error))
            {
                return Result.Failure<IOpenSaveBackup>(error);
            }

            var manifest = await ManifestAsync(zip.GetEntry(SaveBackupEntryRules.ManifestName)!, cancellationToken); // The rules found the one there is.
            var open = new OpenZipSaveBackup(zip, fileName, madeAt, manifest, entries);
            zip = null;
            return Result.Success<IOpenSaveBackup>(open);
        }
        catch (Exception exception) when (IsUnreadable(exception))
        {
            return Result.Failure<IOpenSaveBackup>(Unreadable(exception.Message));
        }
        finally
        {
            zip?.Dispose();
        }
    }

    internal static bool IsUnreadable(Exception exception) =>
        exception is IOException or InvalidDataException or UnauthorizedAccessException or NotSupportedException or JsonException or InvalidOperationException or FormatException;

    internal static Error Unreadable(string cause) =>
        new(DiagnosticCodes.SavePutBackFailed, "This backup can't be read, so nothing was changed.", "Choose another backup.") { Cause = cause };

    private static Result<IOpenSaveBackup> Missing() => Result.Failure<IOpenSaveBackup>(new Error(
        DiagnosticCodes.SavePutBackFailed,
        "There's no backup of that name.",
        "Choose one from the list on Saves, or from saves list."));

    private static async Task<SaveBackupManifest> ManifestAsync(ZipArchiveEntry entry, CancellationToken cancellationToken)
    {
        if (entry.Length > MaxManifestBytes)
        {
            throw new InvalidDataException("The backup's list of files is too long.");
        }

        using var bytes = new MemoryStream();
        await using (var input = await entry.OpenAsync(cancellationToken))
        {
            _ = await BoundedCopy.ToAsync(input, bytes, entry.Length, cancellationToken) ?? throw new InvalidDataException("The backup's list of files isn't as long as it says.");
        }

        bytes.Position = 0;
        var document = await JsonNode.ParseAsync(bytes, _nodes, _document, cancellationToken) as JsonObject ?? throw new InvalidDataException("The backup's list of files isn't one.");
        MigrationChains.SaveBackupManifests.Upgrade(document, entry.Name);
        var manifest = document.Deserialize<SaveBackupManifest>(JsonDefaults.Options)!; // Not null: an object never is.
        IReadOnlyList<string> created = [.. (manifest.Created ?? []).OfType<string>()]; // JSON can say null for either.
        return created.All(SaveBackupEntryRules.IsPlace)
            ? manifest with { Created = created }
            : throw new InvalidDataException("The backup names a file that isn't in your saves folder.");
    }
}
