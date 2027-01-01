using System.IO.Compression;

namespace DAORework.Infrastructure.Headers;

/// <summary>
/// Reads an Aseprite file's cels, a layer's picture in one frame, onto the canvas. A cel can say it's any size, so its
/// pixels are unpacked a row at a time, and only until the file's cels come to the most a header may have.
/// </summary>
internal sealed class AsepriteCels(int width, int height, int depth, byte clear, AsepritePalette palette)
{
    private const int Raw = 0;
    private const int Linked = 1;
    private const int Compressed = 2;

    private long _unpacked;

    /// <returns>The layer's picture in this frame, or null where the cel it links to is empty.</returns>
    public ReadOnlyMemory<byte>? Read(ByteCursor chunk, AsepriteLayer layer)
    {
        var (x, y, opacity, type) = (chunk.Short(), chunk.Short(), chunk.Byte(), chunk.Word());
        chunk.Skip(7); // Its place in the layers' order, which isn't followed (ADR-0065 §2), and room for later.
        if (type == Linked)
        {
            var frame = chunk.Word();
            return frame < layer.Frames.Count ? layer.Frames[frame] : throw new InvalidDataException("A cel links to a frame that isn't before it.");
        }

        if (type is not (Raw or Compressed))
        {
            throw new InvalidDataException("A cel is of a kind its layer can't have.");
        }

        var (across, down) = (chunk.Word(), chunk.Word());
        _unpacked += (long)across * down;
        HeaderPictureChecks.Pixels(_unpacked);
        using var packed = new MemoryStream(chunk.Take(chunk.Left).ToArray());
        using Stream pixels = type == Raw ? packed : new ZLibStream(packed, CompressionMode.Decompress);
        return Paint(pixels, (x, y, across, down), layer, layer.Opacity * opacity / (255d * 255d));
    }

    private byte[] Paint(Stream pixels, (int X, int Y, int Across, int Down) cel, AsepriteLayer layer, double opacity)
    {
        var canvas = new byte[width * height * 4];
        var row = new byte[cel.Across * depth / 8];
        for (var y = cel.Y; y < Math.Min(cel.Y + cel.Down, height); y++)
        {
            ReadRow(pixels, row);
            for (var x = Math.Max(0, cel.X); y >= 0 && x < Math.Min(cel.X + cel.Across, width); x++)
            {
                var to = canvas.AsSpan(((y * width) + x) * 4, 4);
                Color(row, x - cel.X, layer.IsBackground, to);
                to[3] = (byte)Math.Round(to[3] * opacity);
            }
        }

        return canvas;
    }

    private static void ReadRow(Stream pixels, byte[] row)
    {
        try
        {
            pixels.ReadExactly(row);
        }
        catch (IOException exception)
        {
            // The bytes are in memory, so it's never the disk: too few pixels, or a packing .NET's zlib gives up on.
            throw new InvalidDataException("A cel's pixels can't be unpacked.", exception);
        }
    }

    private void Color(byte[] row, int at, bool isBackground, Span<byte> to)
    {
        switch (depth)
        {
            case AsepriteFile.Rgba:
                row.AsSpan(at * 4, 4).CopyTo(to);
                break;
            case AsepriteFile.Grey:
                to[..3].Fill(row[at * 2]);
                to[3] = row[(at * 2) + 1];
                break;
            default:
                if (isBackground || row[at] != clear)
                {
                    palette[row[at]].CopyTo(to);
                }

                break;
        }
    }
}
