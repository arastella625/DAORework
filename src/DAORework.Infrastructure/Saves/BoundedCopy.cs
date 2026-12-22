using System.Security.Cryptography;

namespace DAORework.Infrastructure.Saves;

/// <summary>
/// Reads a file out of a backup, no further than the size the backup says it has (ADR-0068 §1): a zip can say one byte
/// and unpack to a whole drive.
/// </summary>
internal static class BoundedCopy
{
    private const int BufferSize = 81920;

    /// <summary>Copies <paramref name="input"/> and returns its lower-case SHA-256, its zip checksum and its first bytes, or null when it isn't <paramref name="size"/> bytes long.</summary>
    public static async Task<(string Sha256, uint Checksum, byte[] Start)?> ToAsync(Stream input, Stream output, long size, CancellationToken cancellationToken)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var checksum = new ZipChecksum();
        var buffer = new byte[BufferSize];
        byte[] start = [];
        long length = 0;
        int read;
        while ((read = await input.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, cancellationToken)) > 0)
        {
            start = length == 0 ? buffer[..Math.Min(read, 2)] : start;
            length += read;
            if (length > size)
            {
                return null;
            }

            hash.AppendData(buffer, 0, read);
            checksum.Append(buffer.AsSpan(0, read));
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        return length == size ? (Convert.ToHexStringLower(hash.GetHashAndReset()), checksum.Value, start) : null;
    }
}
