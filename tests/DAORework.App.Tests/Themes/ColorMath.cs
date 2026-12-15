using SkiaSharp;

namespace DAORework.App.Tests.Themes;

/// <summary>How two drawn colours differ to the eye, as Art Pass 30c measured it (ADR-0067 §8).</summary>
internal static class ColorMath
{
    /// <returns>The CIELAB delta E: 2.3 is the least anyone notices, 10 is seen at a glance.</returns>
    public static double Apart(SKColor a, SKColor b)
    {
        var (l1, a1, b1) = Lab(a);
        var (l2, a2, b2) = Lab(b);
        return Math.Sqrt(((l1 - l2) * (l1 - l2)) + ((a1 - a2) * (a1 - a2)) + ((b1 - b2) * (b1 - b2)));
    }

    /// <returns>The WCAG contrast ratio, 1 to 21.</returns>
    public static double Contrast(SKColor a, SKColor b)
    {
        var (light, dark) = (Luminance(a), Luminance(b));
        return (Math.Max(light, dark) + 0.05) / (Math.Min(light, dark) + 0.05);
    }

    /// <returns>Whether anyone would call it red: a strong, bright enough colour with red's hue.</returns>
    public static bool IsRed(SKColor color)
    {
        color.ToHsv(out var hue, out var saturation, out var value);
        return saturation >= 40 && value >= 30 && hue is <= 20 or >= 330;
    }

    private static double Luminance(SKColor color) => (0.2126 * Linear(color.Red)) + (0.7152 * Linear(color.Green)) + (0.0722 * Linear(color.Blue));

    private static double Linear(byte channel)
    {
        var share = channel / 255d;
        return share <= 0.04045 ? share / 12.92 : Math.Pow((share + 0.055) / 1.055, 2.4);
    }

    private static (double L, double A, double B) Lab(SKColor color)
    {
        var (r, g, b) = (Linear(color.Red), Linear(color.Green), Linear(color.Blue));
        var x = Root(((0.4124 * r) + (0.3576 * g) + (0.1805 * b)) / 0.9505);
        var y = Root(Luminance(color));
        var z = Root(((0.0193 * r) + (0.1192 * g) + (0.9505 * b)) / 1.089);
        return ((116 * y) - 16, 500 * (x - y), 200 * (y - z));

        static double Root(double share) => share > 216d / 24389 ? Math.Cbrt(share) : ((24389d / 27 * share) + 16) / 116;
    }
}
