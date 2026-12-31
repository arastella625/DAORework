using DAORework.Core.Common;

namespace DAORework.Application.Abstractions;

/// <summary>Asks Nexus which files it holds have an MD5 (ADR-0074). One call is one request, and nothing else is sent.</summary>
public interface INexusFileLookup
{
    /// <returns>Nexus's reply, or <c>DAO_NEXUS_UNREACHABLE</c> or <c>DAO_NEXUS_KEY_REFUSED</c>.</returns>
    Task<Result<NexusReply>> FindAsync(string md5, CancellationToken cancellationToken = default);
}
