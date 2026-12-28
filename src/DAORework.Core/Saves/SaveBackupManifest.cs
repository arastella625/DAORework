namespace DAORework.Core.Saves;

/// <summary>
/// What a backup's <c>manifest.json</c> says that putting it back needs. Version 2 adds what the put-back it was taken
/// before did (ADR-0068 §3); both are empty in every other backup.
/// </summary>
public sealed record SaveBackupManifest
{
    public const int CurrentSchemaVersion = 2;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    /// <summary>Gets the file name of the backup whose saves were put back after this one was taken.</summary>
    public string? PutBackFrom { get; init; }

    /// <summary>Gets the files that put-back added where there were none: what undoing it takes away again.</summary>
    public IReadOnlyList<string> Created { get; init; } = [];

    /// <summary>Gets a value indicating whether that put-back was an undo, and not a backup the player put back by hand.</summary>
    public bool IsUndo { get; init; }
}
