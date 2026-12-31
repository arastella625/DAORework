using Avalonia.Media;
using DAORework.App.Controls;
using DAORework.Core.Looks;

namespace DAORework.App.Themes;

/// <summary>
/// The colours a player's own header is drawn in (ADR-0065 §4): as it was painted, or its greys in hard light over the
/// look's <c>Heading</c>, as our own art is (ADR-0052 §3).
/// </summary>
/// <param name="over">The look's colour, or null to leave the picture's own.</param>
internal sealed class HeaderTint(Color? over)
{
    private readonly (Color Color, byte[] Red, byte[] Green, byte[] Blue)? _lit =
        over is { } color ? (color, LitMask.Lit(color.R), LitMask.Lit(color.G), LitMask.Lit(color.B)) : null;

    /// <returns>The colour of a pixel, given as RGBA. Its alpha stays as it is.</returns>
    public LookColor Of(ReadOnlySpan<byte> pixel)
    {
        if (_lit is not var (color, red, green, blue))
        {
            return new LookColor(pixel[0], pixel[1], pixel[2]);
        }

        var grey = (int)((0.2126 * pixel[0]) + (0.7152 * pixel[1]) + (0.0722 * pixel[2]) + 0.5);
        return new LookColor(
            LitMask.Over(color.R, red[grey], pixel[3]), LitMask.Over(color.G, green[grey], pixel[3]), LitMask.Over(color.B, blue[grey], pixel[3]));
    }

    /// <returns>A layer's pixels in these colours, as RGBA with straight alpha.</returns>
    public byte[] Lay(ReadOnlyMemory<byte> rgba)
    {
        var drawn = rgba.ToArray();
        for (var at = 0; _lit is not null && at < drawn.Length; at += 4)
        {
            if (drawn[at + 3] > 0)
            {
                var color = Of(drawn.AsSpan(at, 4));
                (drawn[at], drawn[at + 1], drawn[at + 2]) = (color.R, color.G, color.B);
            }
        }

        return drawn;
    }
}
