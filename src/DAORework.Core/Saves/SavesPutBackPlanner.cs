namespace DAORework.Core.Saves;

/// <summary>Works out a put-back from the backup and the saves there now (ADR-0068 §1, §3). Pure.</summary>
public static class SavesPutBackPlanner
{
    private static readonly StringComparer _paths = StringComparer.OrdinalIgnoreCase;

    /// <param name="source">The backup's files, and what undoing takes away.</param>
    /// <param name="today">Every file in the saves folder, with the hash of each the backup or the put-back has too.</param>
    /// <param name="guard">What may be written over, when no backup is taken first; null when one is.</param>
    public static SavesPutBackPlan Plan(PutBackSource source, IReadOnlyList<TodaysSaveFile> today, PutBackGuard? guard = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(today);
        var now = today.DistinctBy(file => file.Path, _paths).ToDictionary(file => file.Path, _paths);
        var writes = new List<PutBackFile>();
        var savedSince = new List<TodaysSaveFile>();
        foreach (var entry in source.Entries.OrderBy(e => e.Path, StringComparer.OrdinalIgnoreCase))
        {
            var (hash, there) = (source.Hashes[entry.Path], now.GetValueOrDefault(entry.Path));
            if (there is not null && Same(there.Sha256, hash))
            {
                continue;
            }

            if (there is not null && guard?.MayReplace(there) == false)
            {
                savedSince.Add(there);
                continue;
            }

            writes.Add(new PutBackFile(entry, hash, there?.Sha256));
        }

        var inBackup = source.Entries.Select(e => e.Path).ToHashSet(_paths);
        var added = source.Added.Where(path => !inBackup.Contains(path)).Distinct(_paths).Select(now.GetValueOrDefault).OfType<TodaysSaveFile>().ToList();
        var removals = added.Where(file => file.Sha256 is not null && Same(source.Copies.GetValueOrDefault(file.Path), file.Sha256)).ToList();
        savedSince.AddRange(added.Except(removals));
        var spokenFor = added.Select(file => file.Path).ToHashSet(_paths);
        return new SavesPutBackPlan
        {
            BackupFile = source.FileName,
            MadeAtUtc = source.MadeAtUtc,
            IsUndo = source.IsUndo,
            Writes = writes,
            Removals = [.. removals.Select(file => new PutBackRemoval(file.Path, file.Sha256!))], // Not null, by the Where above.
            SavedSince = savedSince,
            Stays = [.. today.Where(file => !inBackup.Contains(file.Path) && !spokenFor.Contains(file.Path))],
        };
    }

    private static bool Same(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
