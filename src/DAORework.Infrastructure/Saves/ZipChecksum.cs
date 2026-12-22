namespace DAORework.Infrastructure.Saves;

/// <summary>
/// The checksum a zip keeps of each file (CRC-32, as the zip format sets it). .NET reads a damaged entry without checking
/// it, so a save cut short or with a bad byte would be put back as if it were whole.
/// </summary>
internal sealed class ZipChecksum
{
    private const uint Polynomial = 0xEDB88320;

    private static readonly uint[] _table = [.. Enumerable.Range(0, 256).Select(value => Enumerable.Range(0, 8).Aggregate((uint)value, (sum, _) => (sum & 1) == 0 ? sum >> 1 : (sum >> 1) ^ Polynomial))];

    private uint _sum = uint.MaxValue;

    public uint Value => ~_sum;

    public void Append(ReadOnlySpan<byte> bytes)
    {
        foreach (var value in bytes)
        {
            _sum = _table[(byte)(_sum ^ value)] ^ (_sum >> 8);
        }
    }
}
