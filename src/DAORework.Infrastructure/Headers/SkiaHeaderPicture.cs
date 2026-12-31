using DAORework.Core.Headers;
using SkiaSharp;

namespace DAORework.Infrastructure.Headers;

/// <summary>Reads a GIF or a PNG as a header of one layer, which drifts as <i>near</i> (ADR-0065 §3).</summary>
internal static class SkiaHeaderPicture
{
    /// <exception cref="InvalidDataException">It isn't a GIF or PNG, or it's damaged.</exception>
    public static HeaderPicture Read(ReadOnlyMemory<byte> file)
    {
        using var data = SKData.CreateCopy(file.Span);
        using var codec = SKCodec.Create(data);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Gif or SKEncodedImageFormat.Png))
        {
            throw new InvalidDataException("It isn't a GIF or a PNG.");
        }

        var count = Math.Max(1, codec.FrameCount); // A still says it has none.
        HeaderPictureChecks.CanvasAndFrames(codec.Info.Width, codec.Info.Height, count);
        var info = codec.Info.WithColorType(SKColorType.Rgba8888).WithAlphaType(SKAlphaType.Unpremul);
        HeaderPictureChecks.Pixels((long)info.Width * info.Height * count);

        var details = codec.FrameInfo;
        var frames = new List<ReadOnlyMemory<byte>?>(count);
        var times = new List<TimeSpan>(count);
        for (var frame = 0; frame < count; frame++)
        {
            var needs = frame < details.Length ? details[frame].RequiredFrame : -1;
            frames.Add(Decode(codec, info, frame, needs, frames));
            times.Add(HeaderPictureChecks.FrameTime(frame < details.Length ? details[frame].Duration : 0));
        }

        return new HeaderPicture(info.Width, info.Height, times, [new HeaderPictureLayer(HeaderLayerPlace.Near, frames)]);
    }

    // A GIF's frame can be drawn over an earlier one, which Skia then expects to find in the pixels already.
    private static byte[] Decode(SKCodec codec, SKImageInfo info, int frame, int needs, List<ReadOnlyMemory<byte>?> before)
    {
        using var bitmap = new SKBitmap(info);
        if (needs >= 0 && needs < before.Count && before[needs] is { } earlier)
        {
            earlier.Span.CopyTo(bitmap.GetPixelSpan());
        }
        else
        {
            needs = -1;
            bitmap.Erase(SKColors.Transparent);
        }

        return codec.GetPixels(info, bitmap.GetPixels(), new SKCodecOptions(frame, needs)) == SKCodecResult.Success
            ? bitmap.GetPixelSpan().ToArray()
            : throw new InvalidDataException("A frame of it couldn't be decoded.");
    }
}
