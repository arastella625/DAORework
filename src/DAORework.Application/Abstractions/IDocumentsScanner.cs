using DAORework.Core.Common;
using DAORework.Core.Mods.Planning;

namespace DAORework.Application.Abstractions;

/// <summary>
/// Reads what the planner needs to know about a documents folder (ROADMAP P2-06): the hash of each named path that
/// exists, the override files DAORework did not place, and the UIDs <c>Settings\AddIns.xml</c> registers. Read only. Its
/// hashes can come from memory, so a file that looks changed can be read again (ADR-0062 §3).
/// </summary>
public interface IDocumentsScanner : IFreshHashes
{
    Task<Result<DocumentsSnapshot>> ScanAsync(string documentsDirectory, IReadOnlyCollection<string> paths, CancellationToken cancellationToken = default);
}
