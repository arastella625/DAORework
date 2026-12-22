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
        Backups.Remove(backup);
        return Task.CompletedTask;
    }
}
