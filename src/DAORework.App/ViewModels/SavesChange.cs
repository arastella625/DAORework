namespace DAORework.App.ViewModels;

/// <summary>One time saves were put back, or that was undone (ADR-0068 §4). Each has its own backup, so it undoes alone.</summary>
/// <param name="Row">The put-back, as Saves has it.</param>
/// <param name="Saves">Every one of them, and what undoes them.</param>
public sealed record SavesChange(SavesPutBackRow Row, SavesHistoryViewModel Saves) : HistoryChange(HistoryKind.Saves, Row.At)
{
    public override string Text => Saves.Says(Row);

    public override PageViewModel Where => Saves.PutBack;

    public override bool CanUndo => Row.OffersUndo;

    public override string? Note => Row.BackupRemoved ? "Its backup was removed." : null;

    // Pressed again while it works out the preview, it does nothing: a second run would cancel the first.
    public override Task AskToUndoAsync() => Saves.PutBack.AskToUndoCommand is { IsRunning: false } ask ? ask.ExecuteAsync(Row) : Task.CompletedTask;
}
