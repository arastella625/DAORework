using DAORework.Core.Common;
using DAORework.Core.Diagnostics;

namespace DAORework.Core.Saves;

/// <summary>How many backups to keep per profile. Older ones are deleted after a successful backup, never before.</summary>
public sealed record SaveBackupRetention
{
    public const int DefaultKeepLatest = 10;
    public const int MaximumKeepLatest = 1000;

    private SaveBackupRetention(int keepLatest)
    {
        KeepLatest = keepLatest;
    }

    public static SaveBackupRetention Default { get; } = new(DefaultKeepLatest);

    public int KeepLatest { get; }

    public static Result<SaveBackupRetention> Create(int keepLatest) =>
        keepLatest is >= 1 and <= MaximumKeepLatest
            ? Result.Success(new SaveBackupRetention(keepLatest))
            : Result.Failure<SaveBackupRetention>(new Error(
                DiagnosticCodes.SaveBackupRetentionInvalid,
                $"Keep between 1 and {MaximumKeepLatest} backups (got {keepLatest})."));

    /// <summary>
    /// The backups to delete: everything but the newest <see cref="KeepLatest"/> of each kind, so <i>Back up now</i> never
    /// deletes what a recent put-back is undone from (ADR-0068 §4). Undoing one needs the backup its saves came from too, so
    /// that stays as long as the one taken before it does, however old it is.
    /// </summary>
    /// <param name="backups">Every backup the profile has.</param>
    /// <param name="putBackFrom">For each backup taken before a put-back, by file name, the one whose saves were put back.</param>
    public IReadOnlyList<SaveBackup> Expired(IReadOnlyCollection<SaveBackup> backups, IReadOnlyDictionary<string, string> putBackFrom)
    {
        ArgumentNullException.ThrowIfNull(backups);
        ArgumentNullException.ThrowIfNull(putBackFrom);
        var kinds = backups.GroupBy(b => b.Kind).Select(kind => kind.OrderByDescending(b => b.CreatedAtUtc).ThenByDescending(b => b.Path, StringComparer.Ordinal).ToList()).ToList();
        var kept = kinds.SelectMany(kind => kind.Take(KeepLatest)).Select(b => b.FileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var toLookAt = new Queue<string>(kept);
        while (toLookAt.TryDequeue(out var name))
        {
            if (putBackFrom.GetValueOrDefault(name) is { } from && kept.Add(from))
            {
                toLookAt.Enqueue(from); // It may have been taken before a put-back itself, as when an undo is undone.
            }
        }

        return kinds.SelectMany(kind => kind).Where(b => !kept.Contains(b.FileName)).ToList();
    }
}
