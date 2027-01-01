using DAORework.Core.Common;

namespace DAORework.Application.Abstractions;

/// <summary>Opens one of a profile's save backups to read (ADR-0068 §4). It never writes.</summary>
public interface ISaveBackupReader
{
    /// <param name="profileName">The profile whose folder of backups holds it.</param>
    /// <param name="fileName">Its file name, as <c>saves list</c> shows it. One that names another folder is refused.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    Task<Result<IOpenSaveBackup>> OpenAsync(string profileName, string fileName, CancellationToken cancellationToken = default);
}
