namespace DAORework.Core.Saves;

/// <summary>
/// A put-back that has started and not finished (ADR-0068 §3): the backup its saves come from, and the one taken of the
/// saves before it, both by file name, and the saves folder it was writing.
/// </summary>
/// <param name="BackupFile">The backup whose saves are being put back.</param>
/// <param name="BeforeFile">The backup of the saves there were.</param>
/// <param name="IsUndo">Whether it undoes an earlier put-back, so what that one added goes too.</param>
public sealed record SavesPutBackJournal(string BackupFile, string BeforeFile, bool IsUndo)
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    /// <summary>Gets the real path of the <c>Characters</c> folder it writes: a profile can be pointed at another one before it's settled.</summary>
    public required string SavesFolder { get; init; }

    /// <summary>Whether it says enough to go on from: a note edited or damaged may read as one and name nothing.</summary>
    public bool IsWhole() => SaveBackupNames.MadeAt(BackupFile) is not null && SaveBackupNames.MadeAt(BeforeFile) is not null && !string.IsNullOrWhiteSpace(SavesFolder);
}
