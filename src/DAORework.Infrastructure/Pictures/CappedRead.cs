using System.IO.Abstractions;

namespace DAORework.Infrastructure.Pictures;

/// <summary>
/// Reads a file the player picked in one pass, stopping at a limit. Checking the size first and reading after would let a
/// file that grows in between be read whole.
/// </summary>
internal static class CappedRead
{
    /// <returns>The file's bytes, or <see langword="null"/> when it holds more than <paramref name="maxBytes"/>.</returns>
    public static async Task<byte[]?> ReadAtMostAsync(IFileSystem fileSystem, string path, long maxBytes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        await using var stream = fileSystem.File.OpenRead(path);
        using var copy = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (copy.Length + read > maxBytes)
            {
                return null;
            }

            copy.Write(buffer, 0, read);
        }

        return copy.ToArray();
    }
}
