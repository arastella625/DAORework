using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace DAORework.Infrastructure.Tests.Headers;

/// <summary>Writes small Aseprite files, honest or not, a chunk at a time.</summary>
internal sealed class AsepriteBuilder(int width, int height, int depth = 32, byte clear = 0, uint flags = 1)
{
    private readonly List<(int Milliseconds, List<byte[]> Chunks)> _frames = [];

    public AsepriteBuilder Frame(int milliseconds, params byte[][] chunks)
    {
        _frames.Add((milliseconds, [.. chunks]));
        return this;
    }

    public static byte[] Layer(string name, int flags = 1, int type = 0, int level = 0, byte opacity = 255)
    {
        var text = Encoding.UTF8.GetBytes(name);
        return Chunk(0x2004, [.. Words(flags, type, level, 0, 0, 0), opacity, 0, 0, 0, .. Words(text.Length), .. text]);
    }

    public static byte[] Cel(int layer, int x, int y, int width, int height, byte[] pixels, byte opacity = 255, bool raw = false)
    {
        return Chunk(0x2005, [.. Words(layer, x, y), opacity, .. Words(raw ? 0 : 2), .. new byte[7], .. Words(width, height), .. raw ? pixels : Pack(pixels)]);
    }

    public static byte[] Link(int layer, int frame) => Chunk(0x2005, [.. Words(layer, 0, 0), 255, .. Words(1), .. new byte[7], .. Words(frame)]);

    public static byte[] Palette(params byte[][] colours) =>
        Chunk(0x2019, [.. Number(colours.Length), .. Number(0), .. Number(colours.Length - 1), .. new byte[8], .. colours.SelectMany((colour, i) => i == 0 ? [.. Words(1), .. colour, .. Words(3), 1, 2, 3] : (byte[])[.. Words(0), .. colour])]);

    public static byte[] OldPalette(params byte[][] colours) => Chunk(0x0004, [.. Words(1), 0, (byte)colours.Length, .. colours.SelectMany(colour => colour[..3])]);

    public static byte[] Chunk(int type, byte[] data) => [.. Number(data.Length + 6), .. Words(type), .. data];

    public byte[] Build()
    {
        var body = _frames.SelectMany(frame =>
        {
            var chunks = frame.Chunks.SelectMany(chunk => chunk).ToArray();
            return (byte[])[.. Number(chunks.Length + 16), .. Words(0xF1FA, frame.Chunks.Count, frame.Milliseconds, 0), .. Number(frame.Chunks.Count), .. chunks];
        }).ToArray();
        byte[] head = [.. Number(body.Length + 128), .. Words(0xA5E0, _frames.Count, width, height, depth), .. Number((int)flags), .. new byte[10], clear];
        return [.. head, .. new byte[128 - head.Length], .. body];
    }

    private static byte[] Pack(byte[] pixels)
    {
        using var packed = new MemoryStream();
        using (var zlib = new ZLibStream(packed, CompressionLevel.Fastest))
        {
            zlib.Write(pixels);
        }

        return packed.ToArray();
    }

    private static byte[] Words(params int[] values)
    {
        var bytes = new byte[values.Length * 2];
        for (var i = 0; i < values.Length; i++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(i * 2), unchecked((ushort)values[i]));
        }

        return bytes;
    }

    private static byte[] Number(int value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        return bytes;
    }
}
