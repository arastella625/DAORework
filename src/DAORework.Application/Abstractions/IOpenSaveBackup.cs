using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.Application.Abstractions;

/// <summary>
/// A backup held open, so nothing changes it between being checked and being put back. Every entry's name has passed
/// <see cref="SaveBackupEntryRules"/>.
/// </summary>
public interface IOpenSaveBackup : IDisposable
{
    string FileName { get; }

    DateTimeOffset MadeAtUtc { get; }

    SaveBackupManifest Manifest { get; }

    /// <summary>Gets the save files, each by its place under <c>Characters</c>.</summary>
    IReadOnlyList<SaveBackupEntry> Entries { get; }

    /// <summary>Reads every file once and returns its SHA-256 by path, or why the backup can't be used: a program, or a size that isn't true.</summary>
    Task<Result<IReadOnlyDictionary<string, string>>> HashAsync(CancellationToken cancellationToken = default);

    /// <summary>Opens one file to read. It can still fail as it's read, as any file can.</summary>
    Stream Open(SaveBackupEntry entry);
}
