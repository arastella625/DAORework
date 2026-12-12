using DAORework.Core.Common;
using DAORework.Core.Mods.Library;

namespace DAORework.Application.Abstractions;

/// <summary>The list of a mod's pictures in its <c>mod.json</c>, the lead one first (ADR-0049 §6).</summary>
public interface ILibraryPictures
{
    /// <returns>The mod's entry, with its pictures found, or <c>DAO_MOD_NOT_IN_LIBRARY</c> or <c>DAO_MOD_PICTURE_UNREADABLE</c>.</returns>
    Task<Result<LibraryEntry>> ReadAsync(string modId, CancellationToken cancellationToken = default);

    /// <returns>The entry saved with <paramref name="pictures"/> as its list, or <c>DAO_MOD_NOT_IN_LIBRARY</c> or <c>DAO_MOD_PICTURE_UNREADABLE</c>.</returns>
    Task<Result<LibraryEntry>> SaveAsync(string modId, IReadOnlyList<string> pictures, CancellationToken cancellationToken = default);
}
