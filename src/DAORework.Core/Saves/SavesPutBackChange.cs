namespace DAORework.Core.Saves;

/// <summary>One put-back in History (ADR-0068 §4), from the backup taken before it.</summary>
/// <param name="BeforeFile">That backup's file name, which undoing it asks for.</param>
/// <param name="At">When it was made.</param>
/// <param name="SavesFrom">When the saves put back had been backed up, or null when the backup no longer says.</param>
/// <param name="CanUndo">Whether both backups are still there.</param>
public sealed record SavesPutBackChange(string BeforeFile, DateTimeOffset At, DateTimeOffset? SavesFrom, bool CanUndo)
{
    /// <summary>Gets a value indicating whether it undid another put-back. One the player put back by hand says its time instead.</summary>
    public bool IsBackToBefore { get; init; }
}
