namespace DAORework.Core.Headers;

/// <summary>A player's own header, read and within its limits (ADR-0065 §2): its layers, bottom to top, and its frames' times.</summary>
/// <param name="Width">The canvas's width in its own pixels.</param>
/// <param name="Height">The canvas's height in its own pixels.</param>
/// <param name="FrameTimes">How long each frame shows; there is always one.</param>
/// <param name="Layers">The layers that are drawn, bottom to top.</param>
public sealed record HeaderPicture(int Width, int Height, IReadOnlyList<TimeSpan> FrameTimes, IReadOnlyList<HeaderPictureLayer> Layers)
{
    public const int MaxBytes = 4 * 1024 * 1024;
    public const int MaxWidth = 2048;
    public const int MaxHeight = 64;
    public const int MaxFrames = 64;

    /// <summary>The most pixels over all its layers and frames together.</summary>
    public const long MaxPixels = 32_000_000;
}
