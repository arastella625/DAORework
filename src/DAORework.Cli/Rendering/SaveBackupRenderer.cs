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

    /// <summary>The saves a recovery left alone because no backup has them, such as one made since it stopped.</summary>
    public void RenderKept(SavesPutBackPlan done)
    {
        ArgumentNullException.ThrowIfNull(done);
        foreach (var file in done.SavedSince)
        {
            _console.WriteLine($"In no backup, so it stays: {file.Path}");
        }
    }

    /// <summary>The put-back that didn't finish and what can be run about it, or nothing.</summary>
    public void RenderUnfinished(SavesPutBacks putBacks)
    {
        ArgumentNullException.ThrowIfNull(putBacks);
        switch (putBacks.Unfinished)
        {
            case null:
                return;
            case { CanSettle: true }:
                _console.WriteLine("Putting saves back didn't finish. Run: saves recover --finish, or saves recover --rollback");
                return;
            case { Journal: { } journal }:
                _console.WriteLine($"Putting saves back didn't finish in {journal.SavesFolder}, and your saves are in another folder now.");
                _console.WriteLine("Set that documents folder again to finish it, or keep your saves as they are: saves recover --keep");
                break;
            default:
                _console.WriteLine("Putting saves back didn't finish, and DAORework can't tell how far it got: your saves may be a mix of old and new.");
                _console.WriteLine("Keep them as they are, and any backup can be put back again: saves recover --keep");
                break;
        }

        if (putBacks.NewestBefore is { } before)
        {
            _console.WriteLine($"The newest backup from before saves were put back: {before.Path}");
        }
    }

    public void RenderCreated(SaveBackupResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        _console.WriteLine($"Backed up {result.FileCount} file(s), {new ByteSize(result.SourceBytes)}, to: {result.Backup.Path}");
        foreach (var program in result.LeftOut)
        {
            _console.WriteLine($"Left out, as it's a program or a shortcut and not a save: {program}");
        }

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
