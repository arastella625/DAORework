using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Themes;
using SkiaSharp;
using Xunit;

namespace DAORework.App.Tests.Themes;

/// <summary>
/// The window kit's frames and edges as the App draws them (ADR-0067 §2 and §3): corners as drawn, edges in whole repeats
/// without a seam at any scale, tinted by the look, and hairlines alone in a plain look.
/// </summary>
public sealed class KitPieceTests : IDisposable
{
    private static readonly Color _ground = Color.FromRgb(40, 36, 44);

    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes;

    public void Dispose() => Switcher.Apply(AppThemes.Default);

    [AvaloniaTheory]
    [InlineData("frame-card@16", 1)]
    [InlineData("frame-card@16", 2)]
    [InlineData("frame-panel@16", 1)]
    [InlineData("frame-panel@16", 2)]
    [InlineData("frame-sheet@24", 1)]
    [InlineData("frame-sheet@24", 2)]
    public void ItsCorners_AreAsDrawn_InEachLooksHeading(string mask, int scale)
    {
        foreach (var theme in AppThemes.All.Where(theme => theme != AppThemes.Korcari))
        {
            Switcher.Apply(theme);
            using var picture = Draw(new NineSliceFrame { Mask = mask }, 333, 217, scale);
            var size = SizeOf(mask) * scale;

            // The whole mask, lit by the window instead: the same hard light, done another way (ADR-0052 §3).
            using var lit = Draw(new TintedMask { Mark = mask.Split('@')[0], Size = SizeOf(mask), Tint = "Heading" }, 3 * SizeOf(mask), 3 * SizeOf(mask), scale);

            foreach (var (right, bottom) in new[] { (false, false), (true, false), (false, true), (true, true) })
            {
                for (var i = 0; i < size * size; i++)
                {
                    var (x, y) = (i % size, i / size);
                    var expected = lit.GetPixel(x + (right ? 2 * size : 0), y + (bottom ? 2 * size : 0));
                    var drawn = picture.GetPixel(x + (right ? picture.Width - size : 0), y + (bottom ? picture.Height - size : 0));
                    Assert.True(Apart(expected, drawn) <= 4, $"{mask} at {scale}x in {theme.Name}, corner {right}/{bottom} at {x},{y}: {drawn}, not {expected}.");
                }
            }
        }
    }

    [AvaloniaTheory]
    [InlineData(1)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(2)]
    public void AnEdge_HasNoSeam_WhereItRepeats(double scale)
    {
        foreach (var theme in AppThemes.All.Where(theme => theme != AppThemes.Korcari))
        {
            Switcher.Apply(theme);
            foreach (var mask in new[] { "edge-header@6", "edge-change-banner@6", "divider-rule@12" })
            {
                using var picture = Draw(new RepeatedEdge { Mask = mask }, 340, SizeOf(mask), scale);
                AssertNoSeam(picture, Period(mask), 0, 340, SizeOf(mask), scale, down: false, $"{mask} at {scale} in {theme.Name}");
            }

            foreach (var mask in new[] { "frame-card@16", "frame-panel@16", "frame-sheet@24" })
            {
                var corner = SizeOf(mask);
                using var picture = Draw(new NineSliceFrame { Mask = mask }, 340, 220, scale);
                AssertNoSeam(picture, corner, corner, 340 - (2 * corner), corner, scale, down: false, $"{mask}'s top at {scale} in {theme.Name}");
                AssertNoSeam(picture, corner, corner, 220 - (2 * corner), corner, scale, down: true, $"{mask}'s side at {scale} in {theme.Name}");
            }
        }
    }

    /// <summary>184 px holds 7.7 of the iron's 24 px periods, so it is eight of 23: never cut short, nor one long stretch.</summary>
    [AvaloniaFact]
    public void AnEdge_RepeatsWhole_EasedToFit()
    {
        Switcher.Apply(AppThemes.WitchOfTheWilds);
        using var picture = Draw(new RepeatedEdge { Mask = "edge-change-banner@6" }, 184, 6, 1);

        var apart = Enumerable.Range(0, 184 - 23).Max(x => Enumerable.Range(0, 6).Max(y => Apart(picture.GetPixel(x, y), picture.GetPixel(x + 23, y))));
        Assert.True(apart <= 2, $"A repeat is {apart} levels from the next.");
        var moves = Enumerable.Range(0, 22).Max(x => Enumerable.Range(1, 4).Max(y => Apart(picture.GetPixel(x, y), picture.GetPixel(x + 1, y))));
        Assert.True(moves > 2, "The iron has no grain, so this says nothing.");
    }

    [AvaloniaFact]
    public void APlainLook_DrawsAHairline_AndNoMask()
    {
        Switcher.Apply(AppThemes.Korcari);
        var line = (Color)Switcher.DictionaryOf(AppThemes.Korcari)[ThemeTokens.ColorKey("BorderStrong")]!;
        var strong = new SKColor(line.R, line.G, line.B);
        var ground = new SKColor(_ground.R, _ground.G, _ground.B);

        using var frame = Draw(new NineSliceFrame { Mask = "frame-sheet@24" }, 100, 60, 1);
        using var edge = Draw(new RepeatedEdge { Mask = "edge-header@6" }, 100, 6, 1);
        for (var i = 0; i < 100 * 60; i++)
        {
            var (x, y) = (i % 100, i / 100);
            Assert.Equal(x is 0 or 99 || y is 0 or 59 ? strong : ground, frame.GetPixel(x, y));
            if (y < 6)
            {
                Assert.Equal(y == 5 ? strong : ground, edge.GetPixel(x, y));
            }
        }
    }

    [AvaloniaTheory]
    [InlineData(true, 1)]
    [InlineData(false, 2)]
    public void ItFollowsTheLook_AndTheScreensScale(bool otherLook, double scale)
    {
        Switcher.Apply(AppThemes.WitchOfTheWilds);
        var window = Show(new NineSliceFrame { Mask = "frame-card@16" }, 120, 80);
        window.CaptureRenderedFrame()?.Dispose();
        Switcher.Apply(otherLook ? AppThemes.BloodAndShadow : AppThemes.WitchOfTheWilds);
        window.SetRenderScaling(scale);
        using var changed = SKBitmap.Decode(Screenshots.Save(window, "p2.11-04-changed"));
        window.Close();
        using var fresh = Draw(new NineSliceFrame { Mask = "frame-card@16" }, 120, 80, scale);

        Assert.Equal(fresh.Bytes, changed.Bytes);
    }

    [AvaloniaTheory]
    [InlineData("", "frame-card@16")]
    [InlineData("inner", "frame-panel@16")]
    [InlineData("sheet", "frame-sheet@24")]
    public void ACard_WearsTheFrameForWhatItIs(string kind, string mask)
    {
        var card = new Card { Content = new TextBlock { Text = "Words" } };
        card.Classes.Set(kind.Length > 0 ? kind : "plain", true);
        var window = Show(card, 200, 100);
        var frame = card.GetVisualDescendants().OfType<NineSliceFrame>().Single();
        var words = card.GetVisualDescendants().OfType<TextBlock>().Single().TranslatePoint(default, card)!.Value;
        window.Close();

        Assert.Equal(mask, frame.Mask);
        Assert.Equal(card.Bounds.Size, frame.Bounds.Size);
        var edge = kind == "sheet" ? 16 : kind == "inner" ? 4 : 12; // How far the iron's plates, the one rule and the lozenges reach.
        Assert.True(words.X >= edge && words.Y >= edge, $"The words start at {words}, on the frame.");
    }

    // Where one repeat ends and the next begins, the picture may step no more than it does inside a repeat.
    private static void AssertNoSeam(SKBitmap picture, double period, double from, double length, double thickness, double scale, bool down, string what)
    {
        var eased = length / Math.Max(1, Math.Round(length / period));
        var joins = Enumerable.Range(1, (int)Math.Round(length / eased) - 1).Select(i => (from + (i * eased)) * scale).ToArray();
        var across = (int)(thickness * scale);
        var steps = Enumerable.Range((int)Math.Ceiling(from * scale) + 1, (int)(length * scale) - 3).Select(at =>
            (At: at, Step: Enumerable.Range(0, across).Average(i =>
                down ? Apart(picture.GetPixel(i, at), picture.GetPixel(i, at + 1)) : Apart(picture.GetPixel(at, i), picture.GetPixel(at + 1, i)))))
            .ToLookup(step => joins.Any(join => Math.Abs(step.At + 1 - join) <= 1.5), step => step.Step);

        Assert.True(joins.Length > 4, $"{what} has only {joins.Length} joins.");
        Assert.True(steps[true].Max() <= steps[false].Max() + 0.5, $"{what} steps {steps[true].Max():0.00} at a join, and {steps[false].Max():0.00} elsewhere.");
    }

    private static SKBitmap Draw(Control piece, double width, double height, double scale)
    {
        var window = Show(piece, width, height);
        window.SetRenderScaling(scale);
        var picture = SKBitmap.Decode(Screenshots.Save(window, "p2.11-04-piece"));
        window.Close();
        return picture;
    }

    private static Window Show(Control piece, double width, double height)
    {
        var window = new Window { Width = width, Height = height, Background = new SolidColorBrush(_ground), Content = piece };
        window.Show();
        return window;
    }

    private static int SizeOf(string mask) => int.Parse(mask.Split('@')[1], System.Globalization.CultureInfo.InvariantCulture);

    private static int Period(string mask) => mask == "edge-change-banner@6" ? 24 : 16;

    private static int Apart(SKColor one, SKColor other) =>
        Math.Max(Math.Abs(one.Red - other.Red), Math.Max(Math.Abs(one.Green - other.Green), Math.Abs(one.Blue - other.Blue)));
}
