using DAORework.Core.Common;

namespace DAORework.Application.Abstractions;

/// <summary>
/// Copies a picture the player picked into a mod's Library folder, under <c>pictures/</c> (ADR-0049 §4): decoded under a
/// look's limits (50 MB, 100 million pixels), scaled down and kept as a PNG. The picked file is only ever read, and the
/// mod's own files are never changed.
/// </summary>
public interface IModPictureImporter
{
    /// <returns>The copy's path inside the mod's Library folder, or <c>DAO_MOD_PICTURE_UNREADABLE</c> or <c>DAO_MOD_NOT_IN_LIBRARY</c>.</returns>
    Task<Result<string>> ImportAsync(string modId, string sourcePath, CancellationToken cancellationToken = default);
}
