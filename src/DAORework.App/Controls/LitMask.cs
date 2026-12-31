using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using DAORework.App.Themes;
using DAORework.Core.Looks;
using SkiaSharp;

namespace DAORework.App.Controls;

/// <summary>
/// A mask in its colour, lit once when the look changes rather than on every frame: what repeats is drawn as a strip or
/// a tiled brush, which Avalonia can't blend. It is the same hard light <see cref="TintedMask"/> draws (ADR-0052 §3).
/// </summary>
internal sealed class LitMask
{
    private const double FadeEnds = 0.45; // How far down the band a layer that fades at its top is whole.

    private readonly byte[] _rgba;

    private LitMask(byte[] rgba, int width, int height)
    {
        (_rgba, Width, Height) = (rgba, width, height);
    }

    public int Width { get; }

    public int Height { get; }

    public PixelRect All => new(0, 0, Width, Height);

    /// <returns>The backdrop layer's tile, or null when the App doesn't carry its mask.</returns>
    public static LitMask? Draw(HeaderLayer layer, bool twice) => Draw(layer.Mask, HeaderScene.BandHeight, twice, layer.Tint, layer.Fade);

    /// <param name="name">The mask's name, without its size.</param>
    /// <param name="size">The size in its name.</param>
    /// <param name="twice">Whether to take its 2x copy.</param>
    /// <param name="tint">The colour it is drawn in.</param>
    /// <param name="fade">Where it fades out.</param>
    /// <param name="isFirm">Whether its soft edges cover twice as much: a wire 1.5 px thick is mostly edge.</param>
    /// <returns>The mask in <paramref name="tint"/>, or null when the App doesn't carry it.</returns>
    public static LitMask? Draw(string name, int size, bool twice, Color tint, HeaderFade fade = HeaderFade.None, bool isFirm = false)
    {
        using var file = Ornaments.OpenFile(name, size, twice);
        if (file is null)
        {
            return null;
        }

        using var codec = SKCodec.Create(file) ?? throw new InvalidDataException($"{name} is not a picture.");
        using var mask = SKBitmap.Decode(codec, codec.Info.WithColorType(SKColorType.Rgba8888).WithAlphaType(SKAlphaType.Unpremul));
        var rgba = mask.Bytes;
        var (width, height, row) = (mask.Width, mask.Height, mask.RowBytes); // Each read of these asks Skia, so not once a pixel.
        var (red, green, blue) = (Lit(tint.R), Lit(tint.G), Lit(tint.B));
        for (var y = 0; y < height; y++)
        {
            var kept = fade == HeaderFade.Top ? Math.Min(1, (y + 0.5) / height / FadeEnds) : 1;
            for (var i = y * row; i < (y * row) + (width * 4); i += 4)
            {
                var (grey, alpha) = (rgba[i], rgba[i + 3]);
                if (alpha > 0)
                {
                    rgba[i] = Over(tint.R, red[grey], alpha);
                    rgba[i + 1] = Over(tint.G, green[grey], alpha);
                    rgba[i + 2] = Over(tint.B, blue[grey], alpha);
                    var covers = isFirm ? alpha * (510 - alpha) / 255 : alpha; // As if it were laid down twice.
                    rgba[i + 3] = (byte)((covers * kept) + 0.5);
                }
            }
        }

        return new LitMask(rgba, width, height);
    }

    public (LookColor Color, double Alpha) At(int x, int y)
    {
        var i = ((y * Width) + x) * 4;
        return (new LookColor(_rgba[i], _rgba[i + 1], _rgba[i + 2]), _rgba[i + 3] / 255d);
    }

    public WriteableBitmap ToBitmap() => ToBitmap(All);

    /// <returns>One part of the mask, such as the period an edge repeats, end to end <paramref name="times"/> times.</returns>
    public WriteableBitmap ToBitmap(PixelRect part, int times = 1, bool down = false)
    {
        var (across, along) = down ? (1, times) : (times, 1);
        var bitmap = new WriteableBitmap(new PixelSize(part.Width * across, part.Height * along), new Vector(96, 96), PixelFormat.Rgba8888, AlphaFormat.Unpremul);
        using var buffer = bitmap.Lock();
        for (var y = 0; y < part.Height * along; y++)
        {
            var from = (((part.Y + (y % part.Height)) * Width) + part.X) * 4;
            for (var time = 0; time < across; time++)
            {
                Marshal.Copy(_rgba, from, buffer.Address + (y * buffer.RowBytes) + (time * part.Width * 4), part.Width * 4);
            }
        }

        return bitmap;
    }

    // Hard light for every grey: 50% leaves the colour as it is, lighter lightens it and darker darkens it.
    internal static byte[] Lit(byte color)
    {
        var lit = new byte[256];
        for (var i = 0; i < lit.Length; i++)
        {
            var (grey, c) = (i / 255d, color / 255d);
            lit[i] = (byte)Math.Round(255 * (grey <= 0.5 ? 2 * grey * c : 1 - (2 * (1 - grey) * (1 - c))));
        }

        return lit;
    }

    internal static byte Over(byte color, byte lit, byte alpha) => (byte)(((color * (255 - alpha)) + (lit * alpha) + 127) / 255);
}
