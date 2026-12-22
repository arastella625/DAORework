using System.Globalization;
using DAORework.Application.Saves;
using DAORework.Core.Common;
using DAORework.Core.Saves;
using Spectre.Console;

namespace DAORework.Cli.Rendering;

public sealed class SaveBackupRenderer
{
    private readonly IAnsiConsole _console;
    private readonly ModChangeRenderer _changes;

    public SaveBackupRenderer(IAnsiConsole console, ModChangeRenderer changes)
    {
        _console = console;
        _changes = changes;
    }

    public bool Confirm(bool yes, string question) => _changes.Confirm(yes, question);

    public void Say(string message) => _console.WriteLine(message);

    /// <summary>What a put-back does, in the words the window uses, then every file.</summary>
    public void RenderPutBack(SavesPutBackPlan plan)
    {
        foreach (var line in SavesPutBackText.Lines(plan))
        {
            _console.WriteLine(line);
        }

        foreach (var line in SavesPutBackText.Details(plan))
        {
            _console.WriteLine($"  {line}");
        }
    }

    /// <summary>The saves a recovery left alone because they were made since.</summary>
    public void RenderKept(SavesPutBackPlan done)
    {
        ArgumentNullException.ThrowIfNull(done);
        foreach (var file in done.SavedSince)
        {
            _console.WriteLine($"Saved since, so it stays: {file.Path}");
        }
    }

    public void RenderUnfinished() =>
        _console.WriteLine("Putting saves back didn't finish. Run: saves recover --finish, or saves recover --rollback");

    public void RenderCreated(SaveBackupResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        _console.WriteLine($"Backed up {result.FileCount} file(s), {new ByteSize(result.SourceBytes)}, to: {result.Backup.Path}");
        foreach (var deleted in result.Deleted)
        {
            _console.WriteLine($"Removed old backup: {deleted.Path}");
        }
    }

    public void RenderList(string profileName, IReadOnlyList<SaveBackup> backups)
    {
        ArgumentNullException.ThrowIfNull(backups);
        if (backups.Count == 0)
        {
            _console.WriteLine($"No save backups for '{profileName}' yet. Run: saves backup {profileName}");
            return;
        }

        foreach (var backup in backups)
        {
            _console.WriteLine($"{backup.CreatedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}  {new ByteSize(backup.SizeBytes),10}  {backup.Path}{(backup.Kind == SaveBackupKind.BeforePutBack ? "  (from before saves were put back)" : string.Empty)}");
        }
    }
}
