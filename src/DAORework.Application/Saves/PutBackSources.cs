using DAORework.Core.Mods.Apply;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>Which backups a put-back reads (ADR-0068 §3).</summary>
/// <param name="Restore">The backup whose saves go into the saves folder.</param>
/// <param name="IsUndo">Whether what the put-back it was taken before added goes away too.</param>
/// <param name="Known">When settling one that stopped: the other backup, which says what may be written over. Null when a backup is taken first.</param>
public sealed record PutBackSources(string Restore, bool IsUndo, string? Known = null)
{
    /// <summary>Gets when the one that stopped had started, for when <see cref="Known"/> can't be read.</summary>
    public DateTimeOffset StartedAtUtc { get; init; }

    /// <summary>The way out of <paramref name="journal"/>'s put-back that the player chose.</summary>
    public static PutBackSources Settling(SavesPutBackJournal journal, RecoveryChoice choice)
    {
        ArgumentNullException.ThrowIfNull(journal);
        var sources = choice == RecoveryChoice.Finish
            ? new PutBackSources(journal.BackupFile, journal.IsUndo, journal.BeforeFile)
            : new PutBackSources(journal.BeforeFile, IsUndo: true, journal.BackupFile);

        // Only going back may go by the time: what it writes over has a copy in the backup it came from. Finishing writes
        // over the saves from before, so with the backup of them gone those stay.
        var started = choice == RecoveryChoice.Finish ? null : SaveBackupNames.MadeAt(journal.BeforeFile);
        return sources with { StartedAtUtc = started ?? DateTimeOffset.MinValue }; // Unknown: nothing is written over.
    }
}
