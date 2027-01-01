using System.Buffers.Binary;
using DAORework.Core.Headers;

namespace DAORework.Infrastructure.Headers;

/// <summary>
/// Reads an Aseprite file (ADR-0065 §2), as https://github.com/aseprite/aseprite/blob/main/docs/ase-file-specs.md has it:
/// a header, then frames, each a row of chunks that say how long they are. Chunks a header has no use for are passed over.
/// </summary>
internal sealed class AsepriteFile
{
    public const int Rgba = 32;
    public const int Grey = 16;
    private const int Indexed = 8;

    private const ushort Magic = 0xA5E0;
    private const ushort FrameMagic = 0xF1FA;
    private const int HeaderSize = 128;
    private const int ChunkHeaderSize = 6;

    private readonly List<AsepriteLayer> _layers = [];
    private readonly Dictionary<int, bool> _shownAbove = [];
    private readonly AsepritePalette _palette = new();
    private long _pixelsALayer;
    private int _drawn;

    /// <returns>Whether <paramref name="file"/> starts as an Aseprite file does.</returns>
    public static bool IsOne(ReadOnlySpan<byte> file) => file.Length >= HeaderSize && BinaryPrimitives.ReadUInt16LittleEndian(file[4..]) == Magic;

    /// <exception cref="InvalidDataException">It's damaged, or says something that can't be so.</exception>
    /// <exception cref="HeaderPictureRefusedException">It's over a limit, or has a layer that can't be drawn.</exception>
    public HeaderPicture Read(ReadOnlyMemory<byte> file)
    {
        var bytes = new ByteCursor(file);
        var header = new ByteCursor(bytes.Take(HeaderSize));
        header.Skip(6);
        var (frames, width, height, depth) = (header.Word(), header.Word(), header.Word(), header.Word());
        var opacityCounts = (header.DoubleWord() & 1) != 0;
        header.Skip(10);
        var clear = header.Byte();
        HeaderPictureChecks.CanvasAndFrames(width, height, frames);
        if (depth is not (Rgba or Grey or Indexed))
        {
            throw new InvalidDataException("Its colours are of no kind Aseprite has.");
        }

        _pixelsALayer = (long)width * height * frames;
        var cels = new AsepriteCels(width, height, depth, clear, _palette);
        var times = new List<TimeSpan>(frames);
        for (var frame = 0; frame < frames; frame++)
        {
            times.Add(ReadFrame(bytes, cels, opacityCounts, frame));
        }

        HeaderPictureChecks.HasLayers(_drawn);
        return new HeaderPicture(width, height, times, [.. _layers.Where(layer => layer.IsDrawn).Select(layer => layer.ToPicture())]);
    }

    private TimeSpan ReadFrame(ByteCursor bytes, AsepriteCels cels, bool opacityCounts, int index)
    {
        var frame = new ByteCursor(bytes.Take((long)bytes.DoubleWord() - 4));
        if (frame.Word() != FrameMagic)
        {
            throw new InvalidDataException("A frame doesn't start as one does.");
        }

        var oldCount = frame.Word();
        var time = HeaderPictureChecks.FrameTime(frame.Word());
        frame.Skip(2);
        var count = frame.DoubleWord();
        for (long left = count == 0 ? oldCount : count; left > 0; left--)
        {
            var size = frame.DoubleWord();
            var type = frame.Word();
            ReadChunk(type, new ByteCursor(frame.Take((long)size - ChunkHeaderSize)), cels, opacityCounts, index);
        }

        foreach (var layer in _layers.Where(layer => layer.Frames.Count == index))
        {
            layer.Frames.Add(null);
        }

        return time;
    }

    private void ReadChunk(ushort type, ByteCursor chunk, AsepriteCels cels, bool opacityCounts, int frame)
    {
        switch (type)
        {
            case 0x0004:
                _palette.ReadOld(chunk);
                break;
            case 0x2019:
                _palette.Read(chunk);
                break;
            case 0x2004 when frame == 0:
                AddLayer(AsepriteLayer.Read(chunk, opacityCounts, _shownAbove));
                break;
            case 0x2005:
                ReadCel(chunk, cels, frame);
                break;
        }
    }

    // Counted as each is listed, before any cel is drawn: a small file could list thousands.
    private void AddLayer(AsepriteLayer layer)
    {
        _layers.Add(layer);
        _drawn += layer.IsDrawn ? 1 : 0;
        HeaderPictureChecks.Pixels(_pixelsALayer * _drawn);
    }

    private void ReadCel(ByteCursor chunk, AsepriteCels cels, int frame)
    {
        var index = chunk.Word();
        if (index >= _layers.Count || _layers[index].Frames.Count > frame)
        {
            throw new InvalidDataException("A cel is in no layer, or a layer has two in one frame.");
        }

        if (_layers[index] is { IsDrawn: true } layer)
        {
            layer.Frames.Add(cels.Read(chunk, layer));
        }
    }
}
