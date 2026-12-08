using DAORework.Core.Common;

namespace DAORework.Application.Abstractions;

/// <summary>Reads files again right before a change, never trusting a hash kept in memory (ADR-0062).</summary>
public interface IFreshHashes
{
    /// <summary>
    /// Returns the lower-case hex SHA-256 of each path under <paramref name="folder"/> that is a file, read now; a path with
    /// no file is left out. What is read is also what any hash kept in memory becomes, so the next plan sees it.
    /// </summary>
    Task<Result<IReadOnlyDictionary<string, string>>> ReadAgainAsync(string folder, IReadOnlyList<string> relativePaths, CancellationToken cancellationToken = default);
}
