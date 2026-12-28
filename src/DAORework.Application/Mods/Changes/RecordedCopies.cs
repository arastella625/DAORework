using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Mods.Planning;

namespace DAORework.Application.Mods.Changes;

/// <summary>
/// Scans the folder for a plan, and reads again each recorded file that looks changed since DAORework placed it (ADR-0062
/// §3). A remembered hash can be wrong, such a file blocks the plan, and a blocked plan never gets to
/// <see cref="Apply.PlanHashesCheck"/>, so the mod could never be turned off. When a file can't be read, it stays blocked.
/// </summary>
internal static class RecordedCopies
{
    public static async Task<Result<DocumentsSnapshot>> ScanAsync(
        IDocumentsScanner scanner,
        string documents,
        DeploymentRecord record,
        IReadOnlyCollection<string> paths,
        CancellationToken cancellationToken)
    {
        var scanned = await scanner.ScanAsync(documents, paths, cancellationToken);
        if (!scanned.TryGetValue(out var disk, out _))
        {
            return scanned;
        }

        var hashes = new Dictionary<string, string>(disk.Hashes, StringComparer.OrdinalIgnoreCase);
        var changed = record.Files
            .Where(f => hashes.TryGetValue(f.TargetPath, out var hash) && !string.Equals(hash, f.Sha256, StringComparison.OrdinalIgnoreCase))
            .Select(f => f.TargetPath)
            .ToList();
        if (changed.Count == 0 || !(await scanner.ReadAgainAsync(documents, changed, cancellationToken)).TryGetValue(out var fresh, out _))
        {
            return scanned;
        }

        foreach (var (path, hash) in fresh)
        {
            hashes[path] = hash;
        }

        return Result.Success(disk with { Hashes = hashes });
    }
}
