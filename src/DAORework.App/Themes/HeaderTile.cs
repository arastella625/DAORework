using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using DAORework.App.Controls;
using DAORework.Core.Looks;
using SkiaSharp;

namespace DAORework.App.Themes;

/// <summary>
/// One layer's tile in its colour, drawn once when the look changes rather than on every frame. It is the same hard
/// light <see cref="TintedMask"/> draws (ADR-0052 §3).
/// </summary>
internal sealed class HeaderTile
{
    private const double FadeEnds = 0.45; // How far down the band a layer that fades at its top is whole.

    private readonly byte[] _rgba;

    private HeaderTile(byte[] rgba, int width, int height)
    {
        (_rgba, Width, Height) = (rgba, width, height);
    }

    public int Width { get; }

    public int Height { get; }

    /// <returns>The layer's tile, or null when the App doesn't carry its mask.</returns>
    public static HeaderTile? Draw(HeaderLayer layer, bool twice)
    {
        using var file = Ornaments.OpenFile(layer.Mask, HeaderScene.BandHeight, twice);
        if (file is null)
        {
            return null;
        }

        using var codec = SKCodec.Create(file) ?? throw new InvalidDataException($"{layer.Mask} is not a picture.");
        using var mask = SKBitmap.Decode(codec, codec.Info.WithColorType(SKColorType.Rgba8888).WithAlphaType(SKAlphaType.Unpremul));
        var rgba = mask.Bytes;
        var (width, height, row) = (mask.Width, mask.Height, mask.RowBytes); // Each read of these asks Skia, so not once a pixel.
        var (red, green, blue) = (Lit(layer.Tint.R), Lit(layer.Tint.G), Lit(layer.Tint.B));
        for (var y = 0; y < height; y++)
        {
            var kept = layer.Fade == HeaderFade.Top ? Math.Min(1, (y + 0.5) / height / FadeEnds) : 1;
            for (var i = y * row; i < (y * row) + (width * 4); i += 4)
            {
                var (grey, alpha) = (rgba[i], rgba[i + 3]);
                if (alpha > 0)
                {
                    rgba[i] = Over(layer.Tint.R, red[grey], alpha);
                    rgba[i + 1] = Over(layer.Tint.G, green[grey], alpha);
                    rgba[i + 2] = Over(layer.Tint.B, blue[grey], alpha);
                    rgba[i + 3] = (byte)((alpha * kept) + 0.5);
                }
            }
        }

        return new HeaderTile(rgba, width, height);
    }

    public (LookColor Color, double Alpha) At(int x, int y)
    {
        var i = ((y * Width) + x) * 4;
        return (new LookColor(_rgba[i], _rgba[i + 1], _rgba[i + 2]), _rgba[i + 3] / 255d);
    }

    public WriteableBitmap ToBitmap()
    {
        var dpi = 96d * Height / HeaderScene.BandHeight;
        var bitmap = new WriteableBitmap(new PixelSize(Width, Height), new Vector(dpi, dpi), PixelFormat.Rgba8888, AlphaFormat.Unpremul);
        using var buffer = bitmap.Lock();
        for (var y = 0; y < Height; y++)
        {
            Marshal.Copy(_rgba, y * Width * 4, buffer.Address + (y * buffer.RowBytes), Width * 4);
        }

        return bitmap;
    }

    // Hard light for every grey: 50% leaves the colour as it is, lighter lightens it and darker darkens it.
    private static byte[] Lit(byte color)
    {
        var lit = new byte[256];
        for (var i = 0; i < lit.Length; i++)
        {
            var (grey, c) = (i / 255d, color / 255d);
            lit[i] = (byte)Math.Round(255 * (grey <= 0.5 ? 2 * grey * c : 1 - (2 * (1 - grey) * (1 - c))));
        }

        return lit;
    }

    private static byte Over(byte color, byte lit, byte alpha) => (byte)(((color * (255 - alpha)) + (lit * alpha) + 127) / 255);
}
