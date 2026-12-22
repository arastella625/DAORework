using System.IO.Abstractions;
using System.Text.Json;
using DAORework.Application.Abstractions;
using DAORework.Core.Saves;
using DAORework.Infrastructure.Persistence;
using DAORework.Infrastructure.Persistence.Migrations;

namespace DAORework.Infrastructure.Saves;

/// <summary>
/// The note of an unfinished put-back as <c>save-backups/{profile}/put-back.json</c> (ADR-0068 §3), whole or not there.
/// It never replaces one, so two windows can't both start.
/// </summary>
public sealed class FileSavesPutBackJournalStore(IFileSystem fileSystem, ISaveBackupStore store) : ISavesPutBackJournalStore
{
    private const string FileName = "put-back.json";

    public async Task<bool> TryStartAsync(string profileName, SavesPutBackJournal journal, CancellationToken cancellationToken = default)
    {
        var path = PathOf(profileName);
        if (fileSystem.File.Exists(path))
        {
            return false;
        }

        var temp = path + ".tmp";
        fileSystem.Directory.CreateDirectory(store.FolderOf(profileName));
        await fileSystem.File.WriteAllTextAsync(temp, JsonSerializer.Serialize(journal, JsonDefaults.Options), cancellationToken);
        try
        {
            fileSystem.File.Move(temp, path, overwrite: false);
            return true;
        }
        catch (IOException) when (fileSystem.File.Exists(path))
        {
            return false;
        }
    }

    public async Task<SavesPutBackJournal?> LoadAsync(string profileName, CancellationToken cancellationToken = default)
    {
        var path = PathOf(profileName);
        return fileSystem.File.Exists(path)
            ? await MigratingJsonFile.ReadAsync<SavesPutBackJournal>(fileSystem, path, MigrationChains.SavesPutBackJournals, cancellationToken)
            : null;
    }

    public Task DeleteAsync(string profileName, CancellationToken cancellationToken = default)
    {
        fileSystem.File.Delete(PathOf(profileName));
        return Task.CompletedTask;
    }

    private string PathOf(string profileName) => fileSystem.Path.Combine(store.FolderOf(profileName), FileName);
}
