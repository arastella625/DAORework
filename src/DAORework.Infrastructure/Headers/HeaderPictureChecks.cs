using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Headers;

namespace DAORework.Infrastructure.Headers;

/// <summary>
/// The limits of ADR-0065 §2, checked from what a file says about itself before any pixel is unpacked, and what a refusal
/// says. No message names the file: messages reach the log, and a support bundle never holds the name.
/// </summary>
internal static class HeaderPictureChecks
{
    private const int UnsetFrameTime = 100; // What Aseprite gives a new frame, and browsers a GIF's frame with no time.

    public static void CanvasAndFrames(int width, int height, int frames)
    {
        if (width == 0 || height == 0 || frames == 0)
        {
            throw new InvalidDataException("It has no size or no frames.");
        }

        if (width > HeaderPicture.MaxWidth || height > HeaderPicture.MaxHeight)
        {
            throw TooLarge(
                $"That picture is {width} by {height} pixels.",
                $"It can be up to {HeaderPicture.MaxWidth} wide and {HeaderPicture.MaxHeight} tall. Make it smaller, then choose it again.");
        }

        if (frames > HeaderPicture.MaxFrames)
        {
            throw TooLarge($"That picture has {frames} frames.", $"It can have up to {HeaderPicture.MaxFrames}. Take some out, then choose it again.");
        }
    }

    public static void Pixels(long pixels)
    {
        if (pixels > HeaderPicture.MaxPixels)
        {
            throw TooLarge("That picture has too many layers and frames for its size.", "Use fewer, or make it smaller, then choose it again.");
        }
    }

    public static void HasLayers(int drawn)
    {
        if (drawn == 0)
        {
            throw new HeaderPictureRefusedException(new Error(
                DiagnosticCodes.HeaderPictureUnreadable,
                "That picture has no layer to show.",
                "In Aseprite, show at least one layer, save it, then choose it again."));
        }
    }

    public static TimeSpan FrameTime(int milliseconds) => TimeSpan.FromMilliseconds(milliseconds > 0 ? milliseconds : UnsetFrameTime);

    public static HeaderPictureRefusedException TooLarge(string message, string recommendation) =>
        new(new Error(DiagnosticCodes.HeaderPictureTooLarge, message, recommendation));

    public static HeaderPictureRefusedException Tilemap(string layer) =>
        new(new Error(
            DiagnosticCodes.HeaderPictureLayerUnsupported,
            $"The layer \"{layer}\" is a tilemap, which can't be drawn here.",
            "In Aseprite, use Layer > Convert To > Layer, save it, then choose it again."));
}
