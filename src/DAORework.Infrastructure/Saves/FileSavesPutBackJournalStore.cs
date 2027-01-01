using System.IO.Abstractions;
using System.Text.Json;
using DAORework.Application.Abstractions;
using DAORework.Application.Common;
using DAORework.Core.Profiles;
using DAORework.Core.Saves;
using DAORework.Infrastructure.Persistence;
using DAORework.Infrastructure.Persistence.Migrations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DAORework.Infrastructure.Saves;

/// <summary>
/// The note of an unfinished put-back as <c>save-backups/{profile}/put-back.json</c> (ADR-0068 §3), whole and on the disk
/// itself, or not there. It never replaces one, so two windows can't both start.
/// </summary>
public sealed class FileSavesPutBackJournalStore(
    IFileSystem fileSystem, ISaveBackupStore store, IOptions<DaoReworkOptions> options, TimeProvider clock, ILogger<FileSavesPutBackJournalStore> logger)
    : ISavesPutBackJournalStore
{
    private const string FileName = "put-back.json";

    public async Task<bool> TryStartAsync(string profileName, SavesPutBackJournal journal, CancellationToken cancellationToken = default)
    {
        var path = PathOf(profileName);
        if (fileSystem.File.Exists(path))
        {
            return false;
        }

        // Always the same name, so one a crash left behind is written over rather than kept for good.
        var temp = path + ".tmp";
        fileSystem.Directory.CreateDirectory(store.FolderOf(profileName));
        await using (var output = fileSystem.FileStream.New(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await JsonSerializer.SerializeAsync(output, journal, JsonDefaults.Options, cancellationToken);
            output.Flush(flushToDisk: true);
        }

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

    public async Task<IReadOnlyList<SavesPutBackNote>> ListAsync(CancellationToken cancellationToken = default)
    {
        var root = options.Value.SaveBackupsDirectory;
        if (!fileSystem.Directory.Exists(root))
        {
            return [];
        }

        var notes = new List<SavesPutBackNote>();
        foreach (var folder in fileSystem.Directory.EnumerateDirectories(root).Order(StringComparer.OrdinalIgnoreCase))
        {
            var path = fileSystem.Path.Combine(folder, FileName);
            if (fileSystem.File.Exists(path) && ProfileName.Create(fileSystem.Path.GetFileName(folder)).TryGetValue(out var profile, out _))
            {
                notes.Add(new SavesPutBackNote(profile.Value, await ReadAsync(path, cancellationToken)));
            }
        }

        return notes;
    }

    // One move, so a stop can't leave a put-back undone that History still shows, or the other way round.
    public Task EndAsync(string profileName, string? undone, CancellationToken cancellationToken = default)
    {
        var path = PathOf(profileName);
        if (undone is null)
        {
            fileSystem.File.Delete(path);
        }
        else
        {
            fileSystem.File.Move(path, fileSystem.Path.Combine(store.FolderOf(profileName), SaveBackupNames.UndoneMark(undone)), overwrite: true);
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlySet<string>> ListUndoneAsync(string profileName, CancellationToken cancellationToken = default)
    {
        var folder = store.FolderOf(profileName);
        IReadOnlySet<string> undone = !fileSystem.Directory.Exists(folder)
            ? new HashSet<string>()
            : fileSystem.Directory.EnumerateFiles(folder, SaveBackupNames.UndoneMark("*"))
                .Select(path => fileSystem.Path.GetFileNameWithoutExtension(path))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Task.FromResult(undone);
    }

    public Task SetAsideAsync(string profileName, CancellationToken cancellationToken = default)
    {
        var path = PathOf(profileName);
        fileSystem.File.Move(path, $"{path}.{clock.GetUtcNow():yyyyMMdd-HHmmss-fff}.set-aside", overwrite: false);
        return Task.CompletedTask;
    }

    // Null when it isn't a note, or is one a newer DAORework wrote: the player is told so rather than shown an exception.
    private async Task<SavesPutBackJournal?> ReadAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            var journal = await MigratingJsonFile.ReadAsync<SavesPutBackJournal>(fileSystem, path, MigrationChains.SavesPutBackJournals, cancellationToken);
            return journal?.IsWhole() == true ? journal : null;
        }
        catch (Exception exception) when (exception is InvalidDataException or JsonException)
        {
            logger.LogWarning(exception, "The note of an unfinished put-back can't be made out.");
            return null;
        }
    }

    private string PathOf(string profileName) => fileSystem.Path.Combine(store.FolderOf(profileName), FileName);
}
