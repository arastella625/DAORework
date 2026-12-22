using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.Application.Abstractions;

/// <summary>
/// The only port that writes the player's saves folder (ADR-0068 §4), and only <see cref="Saves.SavesPutBackRunner"/>
/// uses it (an architecture test holds that). A file is whole or untouched, and nothing goes through a link below
/// <c>Characters</c>.
/// </summary>
public interface ISavesFolderWriter
{
    /// <summary>Puts one file in place, if what's there is still what the plan found. One that's there already is left.</summary>
    /// <param name="characters">The profile's <c>Characters</c> folder.</param>
    /// <param name="file">The file, its hash, and the hash of what it replaces.</param>
    /// <param name="open">Opens its bytes in the backup.</param>
    /// <param name="cancellationToken">Stops the write; the old file stays.</param>
    Task<Result> WriteAsync(string characters, PutBackFile file, Func<Stream> open, CancellationToken cancellationToken = default);

    /// <summary>Takes away one file a put-back added, if it's still that copy, and the folders that leaves empty.</summary>
    Task<Result> RemoveAsync(string characters, PutBackRemoval file, CancellationToken cancellationToken = default);

    /// <summary>Clears what a write that stopped part way left beside these files, and the folders it made for them.</summary>
    Result RemoveLeftovers(string characters, IEnumerable<string> paths);
}
