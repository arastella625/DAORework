using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using DAORework.App.Controls;
using SkiaSharp;
using Xunit;

namespace DAORework.App.Tests.Themes;

/// <summary>
/// ADR-0052 §3: a mask's grey is laid over the theme's colour with hard light, through Avalonia's own
/// <c>BitmapBlendingMode.HardLight</c>, rendered for real by the headless Skia host. Grey at 50% keeps the colour,
/// darker multiplies it and lighter screens it; where the mask is clear, nothing is drawn.
/// </summary>
public sealed class TintedMaskTests
{
    private static readonly Color _tint = Color.FromRgb(0x40, 0x80, 0xC0);

    // Not black, so a clear area painted black would show.
    private static readonly Color _behind = Color.FromRgb(0x90, 0x30, 0x60);

    // Four bands, left to right: dark grey, middle grey, light grey, and clear.
    private static readonly byte[] _greys = [64, 128, 230];

    [AvaloniaFact]
    public void Grey_IsLaidOverTheTint_WithHardLight()
    {
        var pixels = Render(flat: false);

        Assert.All(Channels(pixels[0]).Zip(Channels(_tint)), c => Near(HardLight(64, c.Second), c.First));
        Assert.All(Channels(pixels[1]).Zip(Channels(_tint)), c => Near(c.Second, c.First));
        Assert.All(Channels(pixels[2]).Zip(Channels(_tint)), c => Near(HardLight(230, c.Second), c.First));
        Assert.Equal(_behind, pixels[3]);
    }

    [AvaloniaFact]
    public void AFlatMask_IsItsShapeInTheTint()
    {
        var pixels = Render(flat: true);

        foreach (var band in pixels[..3])
        {
            Assert.All(Channels(band).Zip(Channels(_tint)), c => Near(c.Second, c.First));
        }

        Assert.Equal(_behind, pixels[3]);
    }

    [AvaloniaFact]
    public void ANamedMask_IsTheTwiceCopy_OnlyOnAScaledScreen()
    {
        var control = new TintedMask { Mark = "mark-shield-ready-lantern", Size = 96, Tint = "Success" };
        var window = new Window { Width = 160, Height = 160, Content = control };
        window.Show();
        Assert.Equal(96, control.Source!.PixelSize.Width);

        window.SetRenderScaling(1.5);
        Assert.Equal(192, control.Source!.PixelSize.Width);

        window.SetRenderScaling(1);
        Assert.Equal(96, control.Source!.PixelSize.Width);
        window.Close();
    }

    /// <summary>On a scaled screen it was drawn at its 100% size once, in the corner of its place, and only a picture shows that.</summary>
    [AvaloniaTheory]
    [InlineData(1.25, false)]
    [InlineData(1.5, false)]
    [InlineData(2, false)]
    [InlineData(1.5, true)]
    [InlineData(2, true)]
    public void OnAScaledScreen_ItFillsItsPlace_StillOrMoving(double scale, bool moves)
    {
        var (once, scaled) = (Edges(1, moves), Edges(scale, moves));

        Assert.True(once.Right - once.Left > 60, $"The lantern is only {once.Right - once.Left} px wide, so this says nothing.");
        Assert.InRange(scaled.Left, (once.Left * scale) - 3, (once.Left * scale) + 3);
        Assert.InRange(scaled.Right, (once.Right * scale) - 3, (once.Right * scale) + 3);
        Assert.InRange(scaled.Bottom, (once.Bottom * scale) - 3, (once.Bottom * scale) + 3);
    }

    /// <summary>A clip's shape and its light are cut from its strip apart, so one could stay on the first picture while the other moved on.</summary>
    [AvaloniaFact]
    public void AClipsPicture_IsTheOneItIsOn_ShapeAndLight()
    {
        using var strip = Strip();
        using var second = Mask();
        var control = new TintedMask { Source = second, Brush = new SolidColorBrush(_tint), Width = 160, Height = 40 };
        var still = Render(control);
        control.Player.Play(strip, new Size(160, 40), ended: null);
        control.Player.Step();

        Assert.Equal(160, control.Player.Frame.X);
        Assert.Equal(still, Render(control));
    }

    [AvaloniaFact]
    public void ClearingTheMark_ClearsItsPicture()
    {
        var control = new TintedMask { Mark = "mark-shield-ready-lantern", Size = 96, Tint = "Success" };
        Assert.NotNull(control.Source);

        control.Mark = null;

        Assert.Null(control.Source); // A row used again for a mod with its own picture must not keep the last one's mark.
    }

    // Where the lantern is drawn, in the screen's pixels.
    private static (int Left, int Right, int Bottom) Edges(double scale, bool moves)
    {
        var control = new TintedMask { Mark = "mark-shield-ready-lantern", Size = 96, Tint = "Success", Moves = moves };
        var window = new Window { Width = 96, Height = 96, Background = Brushes.Black, Content = control };
        Motion.SetIsOn(window, moves);
        window.Show();
        window.SetRenderScaling(scale);
        using var picture = SKBitmap.Decode(Screenshots.Save(window, "p2.11-02-scaled"));
        Assert.Equal(moves, control.Player.Strip is not null);
        window.Close();
        var drawn = Enumerable.Range(0, picture.Width * picture.Height).Select(i => (X: i % picture.Width, Y: i / picture.Width))
            .Where(at => picture.GetPixel(at.X, at.Y).Green > 40).ToArray();
        return (drawn.Min(at => at.X), drawn.Max(at => at.X) + 1, drawn.Max(at => at.Y) + 1);
    }

    // Each band's middle pixel.
    private static Color[] Render(bool flat)
    {
        using var mask = Mask();
        return Render(new TintedMask { Source = mask, Brush = new SolidColorBrush(_tint), Flat = flat, Width = 160, Height = 40 });
    }

    private static Color[] Render(TintedMask control)
    {
        var window = new Window { Width = 160, Height = 40, Background = new SolidColorBrush(_behind), Content = control };
        window.Show();
        using var frame = window.CaptureRenderedFrame() ?? throw new InvalidOperationException("No frame was rendered.");
        window.Content = null;
        window.Close();
        return [.. Enumerable.Range(0, 4).Select(band => PixelAt(frame, (band * 40) + 20, 20))];
    }

    private static Bitmap Mask() => Picture(160, x => x / 40);

    // A clip of three: the first is solid all over, so its shape would show past the second's, which is the mask above.
    private static Bitmap Strip() => Picture(480, x => x is >= 160 and < 320 ? (x - 160) / 40 : 1);

    private static Bitmap Picture(int width, Func<int, int> bandAt)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(width, 40, SKColorType.Rgba8888, SKAlphaType.Unpremul));
        for (var x = 0; x < width; x++)
        {
            for (var y = 0; y < 40; y++)
            {
                var band = bandAt(x);
                bitmap.SetPixel(x, y, band < 3 ? new SKColor(_greys[band], _greys[band], _greys[band], 255) : SKColors.Transparent);
            }
        }

        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = new MemoryStream(data.ToArray());
        return new Bitmap(stream);
    }

    private static Color PixelAt(Bitmap frame, int x, int y)
    {
        var bytes = new byte[4];
        var handle = System.Runtime.InteropServices.GCHandle.Alloc(bytes, System.Runtime.InteropServices.GCHandleType.Pinned);
        try
        {
            frame.CopyPixels(new PixelRect(x, y, 1, 1), handle.AddrOfPinnedObject(), 4, 4);
        }
        finally
        {
            handle.Free();
        }

        return frame.Format == Avalonia.Platform.PixelFormat.Rgba8888
            ? Color.FromRgb(bytes[0], bytes[1], bytes[2])
            : Color.FromRgb(bytes[2], bytes[1], bytes[0]);
    }

    private static int[] Channels(Color color) => [color.R, color.G, color.B];

    // The W3C hard light, with the mask as the top layer: multiply below 50%, screen above it.
    private static int HardLight(int top, int under)
    {
        double source = top / 255d, below = under / 255d;
        var mixed = source <= 0.5 ? 2 * source * below : 1 - (2 * (1 - source) * (1 - below));
        return (int)Math.Round(mixed * 255);
    }

    private static void Near(int expected, int actual) =>
        Assert.True(Math.Abs(expected - actual) <= 3, $"Expected about {expected}, got {actual}.");
}
