using DAORework.Core.Headers;

namespace DAORework.Infrastructure.Headers;

/// <summary>A layer as an Aseprite file lists it, and its picture in each frame read so far.</summary>
/// <param name="Name">Its name, which says how it moves (ADR-0065 §3).</param>
/// <param name="IsDrawn">Whether it is a visible layer of pixels, in no hidden group; the rest are passed over.</param>
/// <param name="IsBackground">Whether it is Aseprite's background layer, where no palette colour is see-through.</param>
/// <param name="Opacity">How opaque it is, 0 to 255.</param>
internal sealed record AsepriteLayer(string Name, bool IsDrawn, bool IsBackground, byte Opacity)
{
    private const int Visible = 1;
    private const int Background = 8;
    private const int Reference = 64;
    private const int Pixels = 0;
    private const int Tilemap = 2;

    public List<ReadOnlyMemory<byte>?> Frames { get; } = [];

    /// <summary>Reads a layer chunk.</summary>
    /// <param name="chunk">The chunk's bytes.</param>
    /// <param name="opacityCounts">Whether the file says its layers' opacity means something.</param>
    /// <param name="shownAbove">Whether each group this one could be in is shown, by level; this one's own is put in.</param>
    public static AsepriteLayer Read(ByteCursor chunk, bool opacityCounts, Dictionary<int, bool> shownAbove)
    {
        var (flags, type, level) = (chunk.Word(), chunk.Word(), chunk.Word());
        chunk.Skip(6); // Its default size, which Aseprite ignores, and its blend mode, which isn't followed (ADR-0065 §2).
        var opacity = chunk.Byte();
        chunk.Skip(3);
        var name = chunk.Text();

        var isShown = (flags & Visible) != 0 && (flags & Reference) == 0 && (level == 0 || shownAbove.GetValueOrDefault(level - 1, true));
        shownAbove[level] = isShown;
        return isShown && type == Tilemap
            ? throw HeaderPictureChecks.Tilemap(name)
            : new AsepriteLayer(name, isShown && type == Pixels, (flags & Background) != 0, opacityCounts ? opacity : byte.MaxValue);
    }

    public HeaderPictureLayer ToPicture() => new(HeaderPictureLayer.PlaceOf(Name), Frames);
}
