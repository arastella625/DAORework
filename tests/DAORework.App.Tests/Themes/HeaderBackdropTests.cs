using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using DAORework.App.Controls;
using DAORework.App.Themes;
using DAORework.Core.Looks;
using SkiaSharp;
using Xunit;

namespace DAORework.App.Tests.Themes;

/// <summary>
/// ADR-0058: each look's world behind the header, readable, drifting only where motion is on and holding still while a
/// clip plays. Steps through the drift by hand, as the timer would.
/// </summary>
public sealed class HeaderBackdropTests : IDisposable
{
    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.

    public void Dispose() => Switcher.Apply(AppThemes.Default);

    [AvaloniaFact]
    public void ALook_HasItsOwnScene_AndKorcariOrALookWithAPictureHasNone()
    {
        Assert.Null(SceneOf(AppThemes.Korcari));
        Assert.Equal(["backdrop-fade-far", "backdrop-fade-air", "backdrop-fade-near"], SceneOf(AppThemes.TheFade)!.Layers.Select(layer => layer.Mask));

        // A look of the player's own takes its base's scene, in its own colours.
        var pink = LookAppearance.Build(Switcher.DictionaryOf(AppThemes.BloodAndShadow), Pink()).Dictionary;
        Switcher.ApplyLook("pink", AppThemes.BloodAndShadow, pink, picture: null);
        var scene = Shown()!;
        Assert.Equal("backdrop-blood-far", scene.Layers[0].Mask);
        Assert.Equal((Color)pink[ThemeTokens.ColorKey("AccentText")]!, scene.Layers[0].Tint);
        Assert.NotEqual(SceneOf(AppThemes.BloodAndShadow)!.Layers[0].Tint, scene.Layers[0].Tint);

        Switcher.ApplyLook("pink", AppThemes.BloodAndShadow, pink, new LookPictureLayer(new DrawingImage(), Stretch.Fill, 0, 1));
        Assert.Null(Shown());
    }

    [AvaloniaTheory]
    [InlineData("witch-of-the-wilds", 0.71)]
    [InlineData("blood-and-shadow", 0.98)]
    [InlineData("the-fade", 0.87)]
    public void ABuiltInLook_IsDrawnWhole_AndItsHeaderReads_WithAnErrorToo(string id, double underError)
    {
        var theme = AppThemes.Find(id)!;
        var (window, backdrop) = Show(theme, HeaderScene.TileWidth);
        Assert.Equal(1, backdrop.Scene!.Strength);
        Assert.Equal(underError, backdrop.Scene.StrengthUnderError); // ADR-0058 §5.

        // Measured on what is on screen, not on the numbers that decided it.
        var words = BrightestDrawn(window, theme);
        Assert.True(Ratio(theme, "TextPrimary", words) >= 4.5 && Ratio(theme, "TextSecondary", words) >= 4.5, $"{theme.Name}: {Ratio(theme, "TextSecondary", words):0.00}.");
        Assert.True(Ratio(theme, "AccentSecondaryText", words) >= 4.5, $"{theme.Name}'s status line: {Ratio(theme, "AccentSecondaryText", words):0.00}.");
        Assert.True(Ratio(theme, "Heading", words) >= 3);

        backdrop.IsUnderError = true;
        var error = BrightestDrawn(window, theme);
        window.Close();
        Assert.True(Ratio(theme, "DangerText", error) >= 4.5, $"{theme.Name}'s error: {Ratio(theme, "DangerText", error):0.00}.");
    }

    [AvaloniaTheory]
    [InlineData("witch-of-the-wilds", "AccentSecondary 0.18 -2,0 | TextSecondary 0.22 -6,0 | Background 0.7 -4,0")]
    [InlineData("blood-and-shadow", "AccentText 0.6 -2,0 | AccentText 0.9 1.5,-6 | Background 0.8 -4,0")]
    [InlineData("the-fade", "Border 0.6 -2,0 | AccentText 0.6 -6,0 | Background 0.8 -4,0")]
    public void ItsLayers_AreTheAdrsTable(string id, string table)
    {
        var theme = AppThemes.Find(id)!;
        var colors = Switcher.DictionaryOf(theme);

        // ADR-0058 §2 and §3: far, the air, near, each with its colour, strength and drift in pixels a second.
        var expected = table.Split(" | ").Select(row => row.Split(' '))
            .Select(row => ((Color)colors[ThemeTokens.ColorKey(row[0])]!, row[1], row[2]));
        Assert.Equal(expected, HeaderScene.For(theme, colors)!.Layers.Select(layer =>
            (layer.Tint, FormattableString.Invariant($"{layer.Strength}"), FormattableString.Invariant($"{layer.Drift.X},{layer.Drift.Y}"))));
    }

    [AvaloniaFact]
    public void ALookChange_DrawsTheNewScene()
    {
        var (window, backdrop) = Show(AppThemes.WitchOfTheWilds, 400);
        window.CaptureRenderedFrame()?.Dispose(); // The old scene has been drawn.
        var (fresh, other) = Show(AppThemes.BloodAndShadow, 400);
        ((Border)window.Content!).Background = ((Border)fresh.Content!).Background;
        backdrop.Scene = other.Scene;
        using var changed = SKBitmap.Decode(Screenshots.Save(window, "p2.11-03-changed"));
        using var expected = SKBitmap.Decode(Screenshots.Save(fresh, "p2.11-03-fresh"));
        window.Close();
        fresh.Close();

        Assert.Equal(expected.Bytes, changed.Bytes); // Not the old scene, nor an empty band.
    }

    [AvaloniaFact]
    public void OnAScaledScreen_TheSharperTilesAreDrawn()
    {
        var (window, _) = Show(AppThemes.WitchOfTheWilds, 400, HeaderScene.BandHeight);
        window.SetRenderScaling(2);
        using var picture = SKBitmap.Decode(Screenshots.Save(window, "p2.11-03-twice"));
        window.Close();

        Assert.Equal(800, picture.Width);
        var detail = Enumerable.Range(0, 799).Average(x =>
            Enumerable.Range(0, 128).Average(y => Math.Abs(picture.GetPixel(x, y).Green - picture.GetPixel(x + 1, y).Green)));
        Assert.True(detail > 1.2, $"{detail:0.00}: about 1.4 with the 2x tiles, and 1.0 with the 1x ones drawn larger.");
    }

    [AvaloniaTheory]
    [InlineData("TextSecondary")]
    [InlineData("AccentSecondaryText")]
    public void ALookWhoseWordsWouldFade_GetsAQuieterBand(string token)
    {
        var dim = LookAppearance.Build(Switcher.DictionaryOf(AppThemes.BloodAndShadow), Pink()).Dictionary;
        dim[ThemeTokens.ColorKey(token)] = Color.FromRgb(0x8A, 0x80, 0x7C); // Just readable on the plain header.

        Assert.InRange(HeaderScene.For(AppThemes.BloodAndShadow, dim)!.Strength, 0.01, 0.9);
    }

    [AvaloniaFact]
    public void ItDrifts_HoldsWhileAClipPlays_AndIsTheStillWithMotionOff()
    {
        var (window, backdrop) = Show(AppThemes.WitchOfTheWilds, 960);
        Assert.False(backdrop.IsDrifting);

        Motion.SetIsOn(window, true);
        Step(backdrop, 20);
        var eased = backdrop.Drifted;
        Assert.InRange(eased, 0.5, 0.99); // It eased in for half a second, then went at full pace.
        Step(backdrop, 20);
        Assert.Equal(eased + 1, backdrop.Drifted, 6);

        Motion.SetClipsPlaying(window, 1);
        Step(backdrop, 11); // Half a second to a stop.
        var held = backdrop.Drifted;
        Step(backdrop, 20);
        Assert.Equal(held, backdrop.Drifted);
        Assert.False(backdrop.IsDrifting);

        Motion.SetClipsPlaying(window, 0);
        Assert.True(backdrop.IsDrifting);
        Step(backdrop, 5);
        Assert.True(backdrop.Drifted > held);

        Motion.SetIsOn(window, false);
        Assert.Equal((0d, false), (backdrop.Drifted, backdrop.IsDrifting));

        Motion.SetIsOn(window, true);
        window.Close();
        Assert.False(backdrop.IsDrifting);
    }

    [AvaloniaFact]
    public void AMarkThatPlays_CountsItself_UntilItRestsOrLeaves()
    {
        var mark = new TintedMask { Size = 96, Width = 96, Height = 96, Tint = "Success", Mark = "mark-shield-one-thing-first-signpost", Moves = true };
        var other = new TintedMask { Size = 96, Width = 96, Height = 96, Tint = "Success", Mark = "mark-shield-ready-lantern", Moves = true };
        var window = new Window { Content = new StackPanel { Children = { mark, other } } };
        Motion.SetIsOn(window, true);
        window.Show();
        Assert.Equal(2, Motion.GetClipsPlaying(window));

        for (var frame = 0; frame < 19; frame++)
        {
            mark.Player.Step();
            other.Player.Step();
        }

        Assert.Equal(1, Motion.GetClipsPlaying(window)); // The signpost rests; the lantern burns on.
        window.Content = null;
        Assert.Equal(0, Motion.GetClipsPlaying(window));
        window.Close();
    }

    [AvaloniaFact]
    public void EveryLook_IsDrawn_WithNoSeamWhereATileRepeats()
    {
        foreach (var theme in AppThemes.All)
        {
            var (window, backdrop) = Show(theme, 1400);
            window.UpdateLayout();
            using var still = SKBitmap.Decode(Screenshots.Save(window, $"p2.11-03-backdrop-{theme.Id}"));
            Motion.SetIsOn(window, true);
            Step(backdrop, 407); // Some odd part of a pixel along.
            using var drifted = SKBitmap.Decode(Screenshots.Save(window, $"p2.11-03-backdrop-{theme.Id}-later"));
            window.Close();

            var surface = still.GetPixel(700, 10);
            if (theme == AppThemes.Korcari)
            {
                Assert.All(Enumerable.Range(0, 1400), x => Assert.Equal(surface, still.GetPixel(x, 90)));
                continue;
            }

            Assert.True(Enumerable.Range(0, 1400).Count(x => still.GetPixel(x, 92) != surface) > 100, $"{theme.Name}'s backdrop isn't drawn.");
            Assert.NotEqual(still.Bytes, drifted.Bytes);

            // The still's tiles meet at 1024; moved by part of a pixel, no two columns may be further apart than they were.
            var steps = Enumerable.Range(0, 1399).Select(x => Between(still, x)).ToArray();
            var later = Enumerable.Range(0, 1399).Select(x => Between(drifted, x)).ToArray();
            Assert.True(steps[1023] <= steps.Take(1023).Max(), $"{theme.Name} has a line where its tiles meet.");
            Assert.True(later.Max() <= steps.Max() * 1.25, $"{theme.Name} has a line at {Array.IndexOf(later, later.Max())} once it has drifted.");
        }
    }

    [AvaloniaTheory]
    [InlineData("witch-of-the-wilds")]
    [InlineData("the-fade")]
    public void TheBand_SitsAtTheBottom_AndAShortHeaderCutsItsTop(string id)
    {
        var theme = AppThemes.Find(id)!;
        using var tall = Picture(theme, 104);
        using var small = Picture(theme, 57); // Today's header, with no status line.

        // No line under the clear sky: the band's first row is nearly the sky, where a scene put in the wrong place is cut.
        Assert.True(Enumerable.Range(0, tall.Width).Average(x => Math.Abs(tall.GetPixel(x, 39).Green - tall.GetPixel(x, 40).Green)) < 1.5, $"{theme.Name} ends in a line.");
        Assert.All(Enumerable.Range(0, 57), y =>
            Assert.True(Enumerable.Range(0, tall.Width).Average(x => Math.Abs(tall.GetPixel(x, 47 + y).Green - small.GetPixel(x, y).Green)) < 0.5, $"Row {y} of the short header isn't the same scene."));
    }

    private static Look Pink() => new() { Id = "look-pink", Name = "Pink", BaseTheme = AppThemes.BloodAndShadow.Id, Accent = "#E84FA0" };

    private static double Between(SKBitmap picture, int x) =>
        Enumerable.Range(40, 64).Average(y => Math.Abs(picture.GetPixel(x, y).Green - picture.GetPixel(x + 1, y).Green));

    // The 98th percentile of the band's pixels that aren't clear sky, as ADR-0058 §5 measures it.
    private static LookColor BrightestDrawn(Window window, AppTheme theme)
    {
        using var picture = SKBitmap.Decode(Screenshots.Save(window, $"p2.11-03-measured-{theme.Id}"));
        var sky = picture.GetPixel(0, 10);
        var drawn = new List<LookColor>();
        for (var y = 40; y < 104; y++)
        {
            for (var x = 0; x < picture.Width; x += 3)
            {
                if (picture.GetPixel(x, y) is var pixel && pixel != sky)
                {
                    drawn.Add(new LookColor(pixel.Red, pixel.Green, pixel.Blue));
                }
            }
        }

        return drawn.OrderBy(color => color.Luminance).ElementAt((int)((drawn.Count - 1) * 0.98));
    }

    private static double Ratio(AppTheme theme, string token, LookColor behind) =>
        DAORework.Core.Looks.Contrast.Ratio(LookAppearance.ToLook(Switcher.DictionaryOf(theme), token), behind);

    private static HeaderScene? Shown() => Avalonia.Application.Current!.Resources[HeaderScene.Key] as HeaderScene;

    private static HeaderScene? SceneOf(AppTheme theme)
    {
        Switcher.Apply(theme);
        return Shown();
    }

    private static SKBitmap Picture(AppTheme theme, double height)
    {
        var (window, _) = Show(theme, HeaderScene.TileWidth, height);
        var picture = SKBitmap.Decode(Screenshots.Save(window, $"p2.11-03-band-{theme.Id}-{height}"));
        window.Close();
        return picture;
    }

    private static (Window Window, HeaderBackdrop Backdrop) Show(AppTheme theme, double width, double height = 104)
    {
        var backdrop = new HeaderBackdrop { Scene = SceneOf(theme) };
        var surface = new SolidColorBrush((Color)Switcher.DictionaryOf(theme)[ThemeTokens.ColorKey("Surface")]!);
        var window = new Window { Width = width, Height = height, Content = new Border { Background = surface, Child = backdrop } };
        window.Show();
        return (window, backdrop);
    }

    private static void Step(HeaderBackdrop backdrop, int times)
    {
        for (var i = 0; i < times; i++)
        {
            backdrop.Step();
        }
    }
}
