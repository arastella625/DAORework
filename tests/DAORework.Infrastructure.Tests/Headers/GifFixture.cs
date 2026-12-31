namespace DAORework.Infrastructure.Tests.Headers;

/// <summary>A GIF written by hand, as SkiaSharp can read one but not write one.</summary>
internal static class GifFixture
{
    /// <returns>Two pixels, both red for half a second; then the second alone turns blue, with no time given.</returns>
    public static byte[] TwoFrames() =>
    [
        .. "GIF89a"u8,
        2, 0, 1, 0, 0x81, 0, 0, // 2 by 1, with four colours for the whole file.
        255, 0, 0, 0, 0, 255, 0, 0, 0, 0, 0, 0,
        0x21, 0xF9, 4, 0x04, 50, 0, 0, 0, // Left in place, 50 hundredths of a second.
        0x2C, 0, 0, 0, 0, 2, 0, 1, 0, 0,
        2, 2, 0x04, 0x0A, 0, // Clear, 0, 0, end.
        0x21, 0xF9, 4, 0x04, 0, 0, 0, 0,
        0x2C, 1, 0, 0, 0, 1, 0, 1, 0, 0,
        2, 2, 0x4C, 0x01, 0, // Clear, 1, end.
        0x3B,
    ];
}
