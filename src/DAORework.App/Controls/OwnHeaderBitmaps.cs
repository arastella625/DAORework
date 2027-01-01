using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using DAORework.App.Themes;
using DAORework.Core.Headers;

namespace DAORework.App.Controls;

/// <summary>The bitmaps of a player's own header, each made when it's first shown. Frames that look the same share one.</summary>
internal sealed class OwnHeaderBitmaps(HeaderPicture picture, HeaderTint tint)
{
    private readonly Dictionary<ReadOnlyMemory<byte>, Bitmap> _made = [];

    public Bitmap Of(ReadOnlyMemory<byte> drawn) => _made.TryGetValue(drawn, out var made) ? made : _made[drawn] = Make(drawn);

    /// <summary>Lets them go. A frame still being drawn holds its own reference.</summary>
    public void Clear()
    {
        foreach (var bitmap in _made.Values)
        {
            bitmap.Dispose();
        }

        _made.Clear();
    }

    private WriteableBitmap Make(ReadOnlyMemory<byte> drawn)
    {
        var (rgba, row) = (tint.Lay(drawn), picture.Width * 4);
        var bitmap = new WriteableBitmap(new PixelSize(picture.Width, picture.Height), new Vector(96, 96), PixelFormat.Rgba8888, AlphaFormat.Unpremul);
        using var buffer = bitmap.Lock();
        for (var y = 0; y < picture.Height; y++)
        {
            Marshal.Copy(rgba, y * row, buffer.Address + (y * buffer.RowBytes), row);
        }

        return bitmap;
    }
}
