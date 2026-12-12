using DAORework.Core.Common;
using DAORework.Core.Mods.Library;

namespace DAORework.Application.Abstractions;

/// <summary>The list of a mod's pictures in its <c>mod.json</c>, the lead one first (ADR-0049 §6).</summary>
public interface ILibraryPictures
{
    /// <summary>
    /// Changes the list as <paramref name="reorder"/> makes it from the list saved now, one change at a time, so a change
    /// made meanwhile is never lost. A list that comes back the same, or null, saves nothing.
    /// </summary>
    /// <returns>The mod's entry as it now is, or <c>DAO_MOD_NOT_IN_LIBRARY</c> or <c>DAO_MOD_PICTURE_UNREADABLE</c>.</returns>
    Task<Result<LibraryEntry>> ChangeAsync(string modId, Func<IReadOnlyList<string>, IReadOnlyList<string>?> reorder, CancellationToken cancellationToken = default);
}
