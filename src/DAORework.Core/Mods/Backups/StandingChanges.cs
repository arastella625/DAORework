using DAORework.Core.Mods.Planning;

namespace DAORework.Core.Mods.Backups;

/// <summary>
/// The backups whose changes still stand (P2.6-70), read as rollback reads them. The record names the backup of the change
/// that made it, and that backup holds the record from before it, which names the next. A backup none of them names belongs
/// to a change that was undone, however long ago, or that died before its journal was written. An empty record that names
/// none is the start; one from before records named their backup keeps every backup older than it. A backup that's gone
/// ends the chain, as nothing older can be undone past it, except the current one's, which keeps them all. History showed
/// an undone change as "Changed no mods". Pure.
/// </summary>
public static class StandingChanges
{
    /// <param name="newestFirst">The backups, newest first.</param>
    /// <param name="record">What is deployed now, or null to keep them all.</param>
    public static IReadOnlyList<DeploymentBackup> Of(IReadOnlyList<DeploymentBackup> newestFirst, DeploymentRecord? record)
    {
        ArgumentNullException.ThrowIfNull(newestFirst);
        var left = newestFirst.ToList();
        if (record?.BackupId is { } current && !left.Exists(b => Is(b, current)))
        {
            return newestFirst;
        }

        var older = left;
        var standing = new List<DeploymentBackup>();
        while (record?.BackupId is { } id)
        {
            var at = left.FindIndex(b => Is(b, id));
            if (at < 0)
            {
                return standing;
            }

            standing.Add(left[at]);
            record = left[at].PreviousRecord;
            left.RemoveAt(at); // Each once, wherever it is: a clock set back leaves them out of order.
            older = left[at..];
        }

        return record is { ActiveModIds.Count: 0, Files.Count: 0 } ? standing : [.. standing, .. older];
    }

    private static bool Is(DeploymentBackup backup, string id) => string.Equals(backup.Id, id, StringComparison.OrdinalIgnoreCase);
}
