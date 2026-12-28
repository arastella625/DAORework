using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>The backup just made, what went into it, and which older backups retention removed.</summary>
public sealed record SaveBackupResult(SaveBackup Backup, int FileCount, long SourceBytes, IReadOnlyList<SaveBackup> Deleted)
{
    /// <summary>Gets the programs and shortcuts among the saves, which no backup holds, each by its place under <c>Characters</c>.</summary>
    public IReadOnlyList<string> LeftOut { get; init; } = [];
}
