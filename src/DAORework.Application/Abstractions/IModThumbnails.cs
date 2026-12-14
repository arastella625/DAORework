using DAORework.Core.Common;

namespace DAORework.Application.Abstractions;

/// <summary>Small copies of the pictures a mod came with, for its page (ADR-0049 §5), made once and kept in a cache.</summary>
public interface IModThumbnails
{
    /// <summary>A PNG no more than a few hundred pixels across, or <c>DAO_MOD_PICTURE_UNREADABLE</c> for a picture that won't do.</summary>
    Task<Result<byte[]>> ReadAsync(string modId, string relativePath, CancellationToken cancellationToken = default);
}
