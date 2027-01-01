namespace DAORework.Core.Saves;

/// <summary>One backup zip of a profile's saves, as found in DAORework's own save-backups folder.</summary>
public sealed record SaveBackup(string Path, DateTimeOffset CreatedAtUtc, long SizeBytes)
{
    /// <summary>Gets how many saves are in it (<see cref="SaveGames.IsSave"/>), or null when the zip can't be read.</summary>
    public int? Saves { get; init; }

    /// <summary>Gets its name in the profile's folder of backups, which is how one is asked for (ADR-0068 §1).</summary>
    public string FileName => Path[(Path.LastIndexOfAny(['/', '\\']) + 1)..];

    public SaveBackupKind Kind => SaveBackupNames.KindOf(FileName);
}
