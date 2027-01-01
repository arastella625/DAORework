namespace DAORework.App.ViewModels;

/// <summary>A change to mods or fixes, which takes every later one made to the same folder with it (P2.11-11).</summary>
/// <param name="Backup">The change, as its tab has it.</param>
/// <param name="Changes">The tab's changes, which it's one of.</param>
/// <param name="Kind">What it was made to.</param>
public sealed record FilesChange(BackupRow Backup, RecoverableChangesViewModel Changes, HistoryKind Kind) : HistoryChange(Kind, Backup.At)
{
    public override string Text => Backup.Change ?? "A change";

    public override PageViewModel Where => Changes;

    public override IReadOnlyList<HistoryChange> Chain => [.. UndoChain.Of(Changes.Backups, Backup).Select(row => this with { Backup = row, At = row.At })];

    public override bool UndoesAlone => Changes.Backups.Count > 0 && Equals(Changes.Backups[0], Backup);

    public override string? OnlyMod => Backup.OnlyMod;

    public override Task AskToUndoAsync() => Changes.RollBackToCommand.ExecuteAsync(Backup);
}
