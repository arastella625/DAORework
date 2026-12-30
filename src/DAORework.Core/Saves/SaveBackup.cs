namespace DAORework.Core.Saves;

/// <summary>One backup zip of a profile's saves, as found in DAORework's own save-backups folder.</summary>
public sealed record SaveBackup(string Path, DateTimeOffset CreatedAtUtc, long SizeBytes)
{
    /// <summary>Gets how many saves are in it (<see cref="SaveGames.IsSave"/>), or null when the zip can't be read.</summary>
    public int? Saves { get; init; }
}
