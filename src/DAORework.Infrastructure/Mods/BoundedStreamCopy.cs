namespace DAORework.Infrastructure.Mods;

/// <summary>Copies a stream that may be bigger than it says, such as an entry of an archive, up to a limit.</summary>
public static class BoundedStreamCopy
{
    private const int BufferBytes = 81920;

    /// <summary>
    /// True when all of <paramref name="source"/> fit in <paramref name="maxBytes"/>; false as soon as it doesn't. It
    /// reads at most one buffer past the limit to find out, and never writes past it.
    /// </summary>
    public static async Task<bool> CopyAsync(Stream source, Stream destination, long maxBytes, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxBytes);
        var buffer = new byte[BufferBytes];
        long copied = 0;
        while (await source.ReadAsync(buffer.AsMemory(), cancellationToken) is var read and > 0)
        {
            // Compared this way round so copied + read can't overflow.
            if (read > maxBytes - copied)
            {
                return false;
            }

            await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            copied += read;
        }

        return true;
    }
}
