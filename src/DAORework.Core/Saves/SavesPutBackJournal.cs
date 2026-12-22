namespace DAORework.Core.Saves;

/// <summary>
/// A put-back that has started and not finished (ADR-0068 §3): the backup its saves come from, and the one taken of the
/// saves before it, both by file name.
/// </summary>
/// <param name="BackupFile">The backup whose saves are being put back.</param>
/// <param name="BeforeFile">The backup of the saves there were.</param>
/// <param name="IsUndo">Whether it undoes an earlier put-back, so what that one added goes too.</param>
public sealed record SavesPutBackJournal(string BackupFile, string BeforeFile, bool IsUndo)
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
}
