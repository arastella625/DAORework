using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>A profile's put-backs for History, newest first, and the one that stopped part way.</summary>
/// <param name="Changes">The put-backs.</param>
/// <param name="Unfinished">The one that stopped, which may be another profile's in the same folder, or null.</param>
public sealed record SavesPutBacks(IReadOnlyList<SavesPutBackChange> Changes, UnfinishedPutBack? Unfinished)
{
    public bool IsUnfinished => Unfinished is not null;

    /// <summary>Gets a value indicating whether the unfinished one still has both its backups, so neither set of saves is lost.</summary>
    public bool HasBothSets { get; init; }

    /// <summary>Gets the newest backup taken before a put-back, for when the unfinished one can't be settled.</summary>
    public SaveBackup? NewestBefore { get; init; }
}
