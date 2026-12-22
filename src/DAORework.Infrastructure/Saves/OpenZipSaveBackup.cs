using System.IO.Compression;
using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Mods.Safety;
using DAORework.Core.Saves;

namespace DAORework.Infrastructure.Saves;

/// <summary>A backup zip whose entries' names have passed <see cref="SaveBackupEntryRules"/>. It owns the zip and the file under it.</summary>
internal sealed class OpenZipSaveBackup(ZipArchive zip, string fileName, DateTimeOffset madeAtUtc, SaveBackupManifest manifest, IReadOnlyList<SaveBackupEntry> entries) : IOpenSaveBackup
{
    public string FileName => fileName;

    public DateTimeOffset MadeAtUtc => madeAtUtc;

    public SaveBackupManifest Manifest => manifest;

    public IReadOnlyList<SaveBackupEntry> Entries => entries;

    public async Task<Result<IReadOnlyDictionary<string, string>>> HashAsync(CancellationToken cancellationToken = default)
    {
        var hashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var entry in entries)
            {
                await using var input = Open(entry);
                if (await BoundedCopy.ToAsync(input, Stream.Null, entry.SizeBytes, cancellationToken) is not var (sha256, checksum, start) || checksum != EntryOf(entry).Crc32)
                {
                    return Result.Failure<IReadOnlyDictionary<string, string>>(ZipSaveBackupReader.Unreadable($"{entry.Path} is damaged in the backup."));
                }

                if (ProgramFiles.HasExecutableHeader(start))
                {
                    return Result.Failure<IReadOnlyDictionary<string, string>>(SaveBackupEntryRules.HasProgram(entry.Path).Error!); // It is a failure.
                }

                hashes.Add(entry.Path, sha256);
            }

            return Result.Success<IReadOnlyDictionary<string, string>>(hashes);
        }
        catch (Exception exception) when (ZipSaveBackupReader.IsUnreadable(exception))
        {
            return Result.Failure<IReadOnlyDictionary<string, string>>(ZipSaveBackupReader.Unreadable(exception.Message));
        }
    }

    public Stream Open(SaveBackupEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return EntryOf(entry).Open();
    }

    public void Dispose() => zip.Dispose();

    private ZipArchiveEntry EntryOf(SaveBackupEntry entry) =>
        zip.GetEntry(SaveBackupEntryRules.FolderPrefix + entry.Path) ?? throw new InvalidOperationException($"'{entry.Path}' isn't in this backup.");
}
