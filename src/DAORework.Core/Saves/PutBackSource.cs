namespace DAORework.Core.Saves;

/// <summary>What a put-back reads: the backup's files with each one's hash, and what undoing also takes away.</summary>
/// <param name="FileName">The backup's file name.</param>
/// <param name="MadeAtUtc">When it was made.</param>
/// <param name="Entries">Its files.</param>
/// <param name="Hashes">Each file's hash, by path.</param>
public sealed record PutBackSource(string FileName, DateTimeOffset MadeAtUtc, IReadOnlyList<SaveBackupEntry> Entries, IReadOnlyDictionary<string, string> Hashes)
{
    /// <summary>Gets a value indicating whether the saves there were before a put-back are going back, so what it added goes.</summary>
    public bool IsUndo { get; init; }

    /// <summary>Gets the files that put-back added.</summary>
    public IReadOnlyList<string> Added { get; init; } = [];

    /// <summary>Gets the hash of each file that put-back wrote, by path: a file it added is taken away only while it is still that copy.</summary>
    public IReadOnlyDictionary<string, string> Copies { get; init; } = new Dictionary<string, string>();
}
