using SkiaSharp;

namespace DAORework.Infrastructure.Pictures;

/// <summary>
/// Decoding an untrusted picture with SkiaSharp, shared by a look's background (ADR-0017) and a mod's pictures
/// (ADR-0049 §5): the format is checked from the file's own bytes and the size from its header, both before any pixel
/// is decoded, and it is shrunk to fit an edge.
/// </summary>
internal static class SkiaPictures
{
    public const long MaxPixels = 100_000_000;

    /// <summary>Why a picture was refused, or null when it was decoded.</summary>
    public enum Refusal
    {
        NotAPicture,
        TooManyPixels,
        Undecodable,
    }

    public static SKBitmap? Decode(byte[] bytes, IReadOnlyCollection<SKEncodedImageFormat> formats, out Refusal? refusal, out (int Width, int Height) size)
    {
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data);
        size = codec is null ? default : (codec.Info.Width, codec.Info.Height);
        refusal = codec is null || !formats.Contains(codec.EncodedFormat)
            ? Refusal.NotAPicture
            : (long)codec.Info.Width * codec.Info.Height > MaxPixels
                ? Refusal.TooManyPixels
                : null;
        if (refusal is not null)
        {
            return null;
        }

        var bitmap = SKBitmap.Decode(codec!, codec!.Info.WithColorType(SKColorType.Rgba8888).WithAlphaType(SKAlphaType.Unpremul));
        refusal = bitmap is null ? Refusal.Undecodable : null;
        return bitmap;
    }

    /// <summary>A copy no longer than <paramref name="maxEdge"/> on its long edge.</summary>
    public static SKBitmap FitWithin(SKBitmap original, int maxEdge)
    {
        ArgumentNullException.ThrowIfNull(original);
        var longEdge = Math.Max(original.Width, original.Height);
        if (longEdge <= maxEdge)
        {
            return original.Copy();
        }

        var scale = (double)maxEdge / longEdge;
        var size = new SKImageInfo(Math.Max(1, (int)Math.Round(original.Width * scale)), Math.Max(1, (int)Math.Round(original.Height * scale)), SKColorType.Rgba8888, SKAlphaType.Unpremul);
        return original.Resize(size, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
    }
}
