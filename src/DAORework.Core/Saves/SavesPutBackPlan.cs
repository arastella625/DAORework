namespace DAORework.Core.Saves;

/// <summary>What putting a backup's saves back does to the saves folder (ADR-0068 §2): shown first, and worked out again at the click.</summary>
public sealed record SavesPutBackPlan
{
    public required string BackupFile { get; init; }

    public required DateTimeOffset MadeAtUtc { get; init; }

    public bool IsUndo { get; init; }

    /// <summary>Gets the files that come back; one that is the same already isn't written.</summary>
    public IReadOnlyList<PutBackFile> Writes { get; init; } = [];

    /// <summary>Gets the files undoing takes away again.</summary>
    public IReadOnlyList<PutBackRemoval> Removals { get; init; } = [];

    /// <summary>Gets the files that would have gone, or been written over, but were saved again since.</summary>
    public IReadOnlyList<TodaysSaveFile> SavedSince { get; init; } = [];

    /// <summary>Gets the files the backup says nothing about.</summary>
    public IReadOnlyList<TodaysSaveFile> Stays { get; init; } = [];

    public bool IsEmpty => Writes.Count == 0 && Removals.Count == 0;

    /// <summary>Whether <paramref name="other"/> is the same change to the same saves, so what was agreed to is still what happens.</summary>
    public bool IsSameAs(SavesPutBackPlan other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return BackupFile == other.BackupFile
            && IsUndo == other.IsUndo
            && Writes.SequenceEqual(other.Writes)
            && Removals.SequenceEqual(other.Removals)
            && SavedSince.SequenceEqual(other.SavedSince)
            && Stays.SequenceEqual(other.Stays);
    }
}
