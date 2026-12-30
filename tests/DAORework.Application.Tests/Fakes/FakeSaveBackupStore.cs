using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.Application.Tests.Fakes;

/// <summary>Save backups in memory, each a minute after the last, from the Unix epoch.</summary>
internal sealed class FakeSaveBackupStore : ISaveBackupStore
{
    private int _clock;

    public List<IReadOnlyList<SaveFile>> Created { get; } = [];

    public List<SaveBackup> Backups { get; } = [];

    /// <summary>Gets or sets a value indicating whether something else has the zips open.</summary>
    public bool CantDelete { get; set; }

    public Task<Result<SaveBackup>> CreateAsync(string profileName, IReadOnlyList<SaveFile> files, SaveBackupManifest? putBack = null, CancellationToken cancellationToken = default)
    {
        Created.Add(files);
        var backup = new SaveBackup($"{profileName}-{_clock}.zip", DateTimeOffset.UnixEpoch.AddMinutes(_clock++), 1) { Saves = files.Count(f => SaveGames.IsSave(f.RelativePath)) };
        Backups.Add(backup);
        return Task.FromResult(Result.Success(backup));
    }

    public Task<IReadOnlyList<SaveBackup>> ListAsync(string profileName, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<SaveBackup>>(Backups.OrderByDescending(b => b.CreatedAtUtc).ToList());

    public string FolderOf(string profileName) => TestPaths.Root("AppData", "save-backups", profileName);

    public Task DeleteAsync(SaveBackup backup, CancellationToken cancellationToken = default)
    {
        if (CantDelete)
        {
            throw new IOException("It's being used by another process.");
        }

        Backups.Remove(backup);
        return Task.CompletedTask;
    }
}
