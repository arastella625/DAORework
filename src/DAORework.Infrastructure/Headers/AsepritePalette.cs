namespace DAORework.Infrastructure.Headers;

/// <summary>The colours of an indexed Aseprite file. One it doesn't list is see-through.</summary>
internal sealed class AsepritePalette
{
    private const int Size = 256; // An indexed pixel is one byte, so colours past it can't be used.
    private const int HasName = 1;

    private readonly byte[] _rgba = new byte[Size * 4];
    private bool _isNew;

    public ReadOnlySpan<byte> this[byte index] => _rgba.AsSpan(index * 4, 4);

    /// <summary>Reads the palette chunk of today's files, with alpha and names.</summary>
    public void Read(ByteCursor chunk)
    {
        _isNew = true;
        chunk.Skip(4);
        var (first, last) = (chunk.DoubleWord(), chunk.DoubleWord());
        chunk.Skip(8);
        for (long index = first; index <= last; index++)
        {
            var hasName = (chunk.Word() & HasName) != 0;
            Set(index, chunk.Take(4).Span);
            if (hasName)
            {
                chunk.Skip(chunk.Word());
            }
        }
    }

    /// <summary>Reads the older palette chunk, which Aseprite still writes; the newer one wins where a file has both.</summary>
    public void ReadOld(ByteCursor chunk)
    {
        if (_isNew)
        {
            return;
        }

        var index = 0;
        for (var packets = chunk.Word(); packets > 0; packets--)
        {
            index += chunk.Byte();
            var count = chunk.Byte();
            for (var left = count == 0 ? Size : count; left > 0; left--)
            {
                var colour = chunk.Take(3).Span;
                Set(index++, [colour[0], colour[1], colour[2], byte.MaxValue]);
            }
        }
    }

    private void Set(long index, ReadOnlySpan<byte> rgba)
    {
        if (index < Size)
        {
            rgba.CopyTo(_rgba.AsSpan((int)index * 4));
        }
    }
}
