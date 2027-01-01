using System.Buffers.Binary;
using System.Text;

namespace DAORework.Infrastructure.Headers;

/// <summary>Reads a file's bytes in order, little-endian. A length that asks for more than is left is refused, never trusted.</summary>
internal sealed class ByteCursor(ReadOnlyMemory<byte> bytes)
{
    private ReadOnlyMemory<byte> _left = bytes;

    public int Left => _left.Length;

    /// <returns>The next <paramref name="count"/> bytes.</returns>
    /// <exception cref="InvalidDataException">There are fewer left.</exception>
    public ReadOnlyMemory<byte> Take(long count)
    {
        if (count < 0 || count > _left.Length)
        {
            throw new InvalidDataException("It ends too early, or one of its lengths is wrong.");
        }

        var taken = _left[..(int)count];
        _left = _left[(int)count..];
        return taken;
    }

    public void Skip(long count) => Take(count);

    public byte Byte() => Take(1).Span[0];

    public ushort Word() => BinaryPrimitives.ReadUInt16LittleEndian(Take(2).Span);

    public short Short() => BinaryPrimitives.ReadInt16LittleEndian(Take(2).Span);

    public uint DoubleWord() => BinaryPrimitives.ReadUInt32LittleEndian(Take(4).Span);

    public string Text() => Encoding.UTF8.GetString(Take(Word()).Span);
}
