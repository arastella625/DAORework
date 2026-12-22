namespace DAORework.Core.Saves;

/// <summary>One file a put-back writes, and the hash of what is there now, or null when nothing is.</summary>
public sealed record PutBackFile(SaveBackupEntry Entry, string Sha256, string? ReplacesSha256)
{
    public string Path => Entry.Path;
}
