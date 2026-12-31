using Avalonia.Controls;
using DAORework.App.Controls;
using DAORework.Core.Looks;

namespace DAORework.App.Themes;

/// <summary>
/// How strongly a backdrop may be drawn (ADR-0058 §5, ADR-0017's rule for text over a picture): as its looks are drawn,
/// or less when the header's words wouldn't keep their contrast over the band's brightest part.
/// </summary>
internal static class HeaderReadability
{
    /// <summary>Below this a pixel is clear sky, which would make the band seem darker than its scene.</summary>
    public const double Drawn = 0.02;

    private const double Percentile = 0.98; // So a few sparks don't quiet the whole band, and a bright sky does.
    private const int Step = 4; // One pixel in sixteen: the brightest part doesn't hang on single pixels.

    /// <returns>The share of their strength the layers keep, 0 to 1, and the share they keep under an error.</returns>
    public static (double Words, double Error) Measure(IReadOnlyList<HeaderLayer> layers, ResourceDictionary colors)
    {
        var drawn = layers.Select(layer => (Layer: layer, Tile: LitMask.Draw(layer, twice: false))).Where(layer => layer.Tile is not null)
            .Select(layer => (layer.Layer, Tile: layer.Tile!)).ToList();
        return Measure((surface, kept) => Brightest(drawn, surface, kept), colors);
    }

    /// <param name="brightest">The brightest colour behind the words, over a surface, at a share of its strength.</param>
    /// <param name="colors">The look's colours.</param>
    /// <returns>As <see cref="Measure(IReadOnlyList{HeaderLayer}, ResourceDictionary)"/>.</returns>
    public static (double Words, double Error) Measure(Func<LookColor, double, LookColor> brightest, ResourceDictionary colors)
    {
        var surface = LookAppearance.ToLook(colors, "Surface");
        List<TextRequirement> words =
        [
            new(LookAppearance.ToLook(colors, "TextPrimary"), Contrast.Text),
            new(LookAppearance.ToLook(colors, "TextSecondary"), Contrast.Text),
            new(LookAppearance.ToLook(colors, "AccentSecondaryText"), Contrast.Text), // The status lines, when nothing is wrong.
            new(LookAppearance.ToLook(colors, "Heading"), Contrast.LargeOrUi),
        ];
        var kept = Highest(100, percent => Readable(brightest(surface, percent / 100d), words));
        words.Add(new(LookAppearance.ToLook(colors, "DangerText"), Contrast.Text));
        return (kept / 100d, Highest(kept, percent => Readable(brightest(surface, percent / 100d), words)) / 100d);
    }

    /// <returns>The brightest of <paramref name="seen"/> but for its brightest specks, or <paramref name="surface"/> when nothing is drawn.</returns>
    public static LookColor BrightestOf(List<LookColor> seen, LookColor surface)
    {
        if (seen.Count == 0)
        {
            return surface;
        }

        var byLight = seen.ConvertAll(color => (color.Luminance, Color: color));
        byLight.Sort((a, b) => a.Luminance.CompareTo(b.Luminance));
        return byLight[(int)Math.Floor((byLight.Count - 1) * Percentile)].Color;
    }

    private static bool Readable(LookColor behind, List<TextRequirement> words) =>
        words.All(word => Contrast.Ratio(word.Color, behind) >= word.Needed);

    // The highest whole percent that passes, or 0. A quieter band is a darker one, so it passes below that too.
    private static int Highest(int most, Func<int, bool> passes)
    {
        if (passes(most))
        {
            return most;
        }

        var (low, high) = (0, most);
        while (high - low > 1)
        {
            var middle = (low + high) / 2;
            (low, high) = passes(middle) ? (middle, high) : (low, middle);
        }

        return low;
    }

    private static LookColor Brightest(List<(HeaderLayer Layer, LitMask Tile)> drawn, LookColor surface, double kept)
    {
        var samples = new List<LookColor>();
        for (var y = 0; y < HeaderScene.BandHeight; y += Step)
        {
            for (var x = 0; x < HeaderScene.TileWidth; x += Step)
            {
                var seen = surface;
                var most = 0d;
                foreach (var (layer, tile) in drawn)
                {
                    var (color, alpha) = tile.At(x, y);
                    seen = Contrast.Over(seen, color, alpha * layer.Strength * kept);
                    most = Math.Max(most, alpha);
                }

                if (most > Drawn)
                {
                    samples.Add(seen);
                }
            }
        }

        return BrightestOf(samples, surface);
    }
}
