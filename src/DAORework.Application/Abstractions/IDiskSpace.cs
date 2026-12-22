namespace DAORework.Application.Abstractions;

/// <summary>How much room there is where a folder really is, with every junction or link on the way followed.</summary>
public interface IDiskSpace
{
    /// <summary>The free bytes, or null when the drive doesn't say.</summary>
    long? FreeAt(string folder);
}
