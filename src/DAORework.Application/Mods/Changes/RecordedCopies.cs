using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Mods.Planning;

namespace DAORework.Application.Mods.Changes;

/// <summary>
/// Reads again each recorded file that looks changed since DAORework placed it (ADR-0062 §3), as a remembered hash can be
/// wrong. In a plan such a file blocks it, and a blocked plan never gets to <see cref="Apply.PlanHashesCheck"/>, so the mod
/// could never be turned off; on Fixes it hides the fix's switch. When a file can't be read, it still counts as changed.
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

        return Result.Success(disk with { Hashes = await ReadAgainAsync(scanner, documents, record, disk.Hashes, cancellationToken) });
    }

    /// <summary><paramref name="remembered"/>, with what each recorded file that looks changed really holds.</summary>
    public static async Task<IReadOnlyDictionary<string, string>> ReadAgainAsync(
        IFreshHashes files,
        string folder,
        DeploymentRecord record,
        IReadOnlyDictionary<string, string> remembered,
        CancellationToken cancellationToken)
    {
        var hashes = new Dictionary<string, string>(remembered, StringComparer.OrdinalIgnoreCase);
        var changed = record.Files
            .Where(f => hashes.TryGetValue(f.TargetPath, out var hash) && !string.Equals(hash, f.Sha256, StringComparison.OrdinalIgnoreCase))
            .Select(f => f.TargetPath)
            .ToList();
        if (changed.Count == 0 || !(await files.ReadAgainAsync(folder, changed, cancellationToken)).TryGetValue(out var fresh, out _))
        {
            return hashes;
        }

        foreach (var (path, hash) in fresh)
        {
            hashes[path] = hash;
        }

        return hashes;
    }
}
