using DAORework.Core.Headers;
using DAORework.Core.Looks;

namespace DAORework.App.Themes;

/// <summary>
/// How bright a header of the player's own is behind words (ADR-0065 §6): its layers put together in each frame, as they
/// stand before they drift, and the brightest frame counts.
/// </summary>
internal sealed class OwnHeaderBrightness
{
    private const int Samples = 20_000; // Over all its frames: the brightest part doesn't hang on single pixels.

    private readonly List<List<(LookColor Color, double Alpha)>> _frames;

    public OwnHeaderBrightness(HeaderPicture picture, HeaderTint tint)
    {
        var frames = Different(picture);
        var pixels = picture.Width * picture.Height;
        var step = Math.Max(1, (int)((long)pixels * frames.Count / Samples)) | 1; // Odd, so it doesn't run down one column.
        _frames = frames.ConvertAll(layers => Enumerable.Range(0, (pixels + step - 1) / step)
            .Select(sample => Together(layers, tint, sample * step * 4)).Where(seen => seen.Alpha > HeaderReadability.Drawn).ToList());
    }

    /// <returns>The brightest colour behind the words when it is drawn over <paramref name="surface"/> at <paramref name="kept"/> of its strength.</returns>
    public LookColor Over(LookColor surface, double kept) =>
        _frames.Select(frame => HeaderReadability.BrightestOf(frame.ConvertAll(seen => Contrast.Over(surface, seen.Color, seen.Alpha * kept)), surface))
            .MaxBy(color => color.Luminance);

    // Each frame's layers, bottom to top, once for the frames that look the same: those share their layers' pictures.
    private static List<ReadOnlyMemory<byte>[]> Different(HeaderPicture picture)
    {
        var numbers = new Dictionary<ReadOnlyMemory<byte>, int>();
        int NumberOf(ReadOnlyMemory<byte> drawn) => numbers.TryGetValue(drawn, out var number) ? number : numbers[drawn] = numbers.Count;
        return Enumerable.Range(0, picture.FrameTimes.Count)
            .Select(frame => picture.Layers.Select(layer => layer.Frames[frame]).OfType<ReadOnlyMemory<byte>>().ToArray())
            .DistinctBy(layers => string.Join(',', layers.Select(NumberOf)))
            .ToList();
    }

    // One pixel of every layer, bottom to top, as one colour with one alpha.
    private static (LookColor Color, double Alpha) Together(ReadOnlyMemory<byte>[] layers, HeaderTint tint, int at)
    {
        double red = 0, green = 0, blue = 0, alpha = 0;
        foreach (var layer in layers)
        {
            var pixel = layer.Span.Slice(at, 4);
            var (color, over) = (tint.Of(pixel), pixel[3] / 255d);
            red = (color.R * over) + (red * (1 - over));
            green = (color.G * over) + (green * (1 - over));
            blue = (color.B * over) + (blue * (1 - over));
            alpha = over + (alpha * (1 - over));
        }

        byte Whole(double part) => (byte)Math.Round(part / alpha);
        return alpha == 0 ? (default, 0) : (new LookColor(Whole(red), Whole(green), Whole(blue)), alpha);
    }
}
