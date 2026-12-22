namespace DAORework.Application.Abstractions;

/// <summary>
/// Keeps two copies of DAORework, or the window and the command line, off one saves folder at once (ADR-0068, amended).
/// It's for the folder and not the profile, as two profiles can share one. The system lets it go if DAORework dies.
/// </summary>
public interface ISavesFolderLock
{
    /// <summary>Takes it until it's disposed, or returns null when something else has it. It never waits.</summary>
    /// <param name="savesFolder">The real path of a <c>Characters</c> folder, with every link followed. Nothing is written there.</param>
    /// <exception cref="IOException">DAORework's own folder can't be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The player has no right to write there.</exception>
    IDisposable? TryTake(string savesFolder);
}
