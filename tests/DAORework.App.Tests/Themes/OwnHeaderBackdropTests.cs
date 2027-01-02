using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using DAORework.App.Controls;
using DAORework.App.Themes;
using DAORework.Core.Headers;
using DAORework.Core.Looks;
using SkiaSharp;
using Xunit;

namespace DAORework.App.Tests.Themes;

/// <summary>ADR-0065 §2 to §6: a picture of the player's own behind the header, its layers, timing, colours and fade.</summary>
public sealed class OwnHeaderBackdropTests : IDisposable
{
    private static readonly SKColor _red = new(200, 0, 0);
    private static readonly SKColor _dim = new(40, 40, 40);

    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.

    public void Dispose() => Switcher.Apply(AppThemes.Default);

    [AvaloniaFact]
    public void Layers_AreDrawnWhereTheirNamesPutThem()
    {
        // Eight wide in a window of 28: the middle one is at 10, and one that repeats lines up with it.
        var (middle, _) = Show(Of(8, 64, HeaderLayerPlace.Middle, Column(8, 64, 0, _red)), 28);
        var (ground, _) = Show(Of(8, 64, HeaderLayerPlace.Ground, Column(8, 64, 0, _red)), 28);

        Assert.Equal([10], Columns(middle));
        Assert.Equal([2, 10, 18, 26], Columns(ground));
    }

    [AvaloniaFact]
    public void ASmallPicture_IsDrawnLargerByAWholeNumber_WithSquarePixels()
    {
        var (window, _) = Show(Of(4, 30, HeaderLayerPlace.Middle, Column(4, 30, 0, _red)), 40);
        using var picture = Capture(window, "small");

        Assert.Equal([16, 17], Enumerable.Range(0, 40).Where(x => picture.GetPixel(x, 100).Red > 150)); // Twice, not 2.13 times.
        Assert.NotEqual(_red, picture.GetPixel(16, 43)); // 60 tall, at the bottom of 104.
        Assert.Equal(_red, picture.GetPixel(16, 44));
    }

    [AvaloniaTheory]
    [InlineData(HeaderLayerPlace.Far, 2)]
    [InlineData(HeaderLayerPlace.Near, 4)]
    [InlineData(HeaderLayerPlace.Air, 6)]
    [InlineData(HeaderLayerPlace.Ground, 0)]
    [InlineData(HeaderLayerPlace.Middle, 0)]
    public void OnlyFarNearAndAir_Drift_ToTheLeft(HeaderLayerPlace place, int speed)
    {
        var (window, backdrop) = Show(Of(100, 64, place, Column(100, 64, 80, _red)), 100);
        Motion.SetIsOn(window, true);
        Assert.Equal(speed > 0, backdrop.IsMoving); // One frame that stays put needs no timer.

        Step(backdrop, 200); // Ten seconds, less the quarter it eases in over.
        Motion.SetClipsPlaying(window, 1);
        Step(backdrop, 11); // Eased to a stop where it got to: a capture runs the timer, which would move it on.
        Assert.False(backdrop.IsMoving);

        Assert.Equal([80 - (int)(backdrop.Drifted * speed)], Columns(window));
    }

    [AvaloniaFact]
    public void Frames_KeepTheFilesOwnTiming_AndStartAgain()
    {
        var picture = Frames([1000, 70, 260], Column(8, 64, 0, _red), Column(8, 64, 1, _red), Column(8, 64, 2, _red));
        var (window, backdrop) = Show(picture, 8);
        Motion.SetIsOn(window, true); // Nothing is captured below: that runs the timer, which would add to these times.

        backdrop.Step(TimeSpan.FromMilliseconds(999));
        Assert.Equal(0, backdrop.Frame);
        backdrop.Step(TimeSpan.FromMilliseconds(1));
        Assert.Equal(1, backdrop.Frame);
        backdrop.Step(TimeSpan.FromMilliseconds(69));
        Assert.Equal(1, backdrop.Frame);
        backdrop.Step(TimeSpan.FromMilliseconds(1));
        Assert.Equal(2, backdrop.Frame);
        backdrop.Step(TimeSpan.FromMilliseconds(260));
        Assert.Equal(0, backdrop.Frame);
    }

    [AvaloniaFact]
    public void ItEasesToItsFirstFrame_WhileAClipPlays_AndIsTheStillWithMotionOff()
    {
        var (window, backdrop) = Show(Frames([100, 5000], Column(8, 64, 0, _red), Column(8, 64, 1, _red)), 8);
        Assert.Equal((0, false), (backdrop.Frame, backdrop.IsMoving));

        Motion.SetIsOn(window, true);
        Step(backdrop, 20);
        Assert.Equal((1, true), (backdrop.Frame, backdrop.IsMoving));
        Assert.Equal([1], Columns(window)); // Four seconds left in it, so the timer can't pass it.

        Motion.SetClipsPlaying(window, 1);
        Step(backdrop, 5);
        Assert.Equal((1, true), (backdrop.Frame, backdrop.IsMoving)); // Still easing.
        Step(backdrop, 6);
        Assert.Equal((0, false), (backdrop.Frame, backdrop.IsMoving));

        Motion.SetClipsPlaying(window, 0);
        Assert.True(backdrop.IsMoving);
        Step(backdrop, 20);
        Motion.SetIsOn(window, false);
        Assert.Equal((0, 0d, false), (backdrop.Frame, backdrop.Drifted, backdrop.IsMoving));

        Motion.SetIsOn(window, true);
        window.Close();
        Assert.False(backdrop.IsMoving);
    }

    [AvaloniaFact]
    public void Korcari_KeepsItsHeaderPlain_AndALookOnItToo()
    {
        var (window, backdrop) = Show(Of(8, 64, HeaderLayerPlace.Far, Column(8, 64, 0, _red)), 8, AppThemes.Korcari);
        Motion.SetIsOn(window, true);

        Assert.Null(backdrop.Look);
        Assert.Empty(Columns(window));
        Assert.False(backdrop.IsMoving);

        var plain = new Look { Id = "look-plain", Name = "Plain", BaseTheme = AppThemes.Korcari.Id, Accent = "#E84FA0" };
        Switcher.ApplyLook(plain.Id, AppThemes.Korcari, LookAppearance.Build(Switcher.DictionaryOf(AppThemes.Korcari), plain).Dictionary, picture: null);
        Assert.Null(Avalonia.Application.Current!.Resources[HeaderLook.Key]);
    }

    [AvaloniaFact]
    public void InTheLooksColours_ItsGreysTakeTheHeading()
    {
        var (window, backdrop) = Show(Of(8, 64, HeaderLayerPlace.Middle, Column(8, 64, 0, new SKColor(128, 128, 128))), 8);
        backdrop.WordsEnd = -200; // All of it as painted.
        backdrop.InLookColours = true;
        using var picture = Capture(window, "look-colours");

        var heading = (Color)Switcher.DictionaryOf(AppThemes.Default)[ThemeTokens.ColorKey("Heading")]!;
        var drawn = picture.GetPixel(0, 80);
        Assert.InRange(Math.Abs(drawn.Red - heading.R) + Math.Abs(drawn.Green - heading.G) + Math.Abs(drawn.Blue - heading.B), 0, 6); // Middle grey is the colour itself.
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void ABrightPicture_IsFaintBehindTheWords_AndAsPaintedPastThem(bool isUnderError)
    {
        // Bright only in its second frame, which is the one that counts, and long enough to capture.
        var (window, backdrop) = Show(Frames([100, 5000], Whole(400, _dim), Whole(400, new SKColor(240, 240, 230))), 400);
        (backdrop.WordsEnd, backdrop.IsUnderError) = (100, isUnderError);
        Motion.SetIsOn(window, true);
        backdrop.Step(TimeSpan.FromMilliseconds(100));
        using var picture = Capture(window, $"bright-{isUnderError}");

        var colors = Switcher.DictionaryOf(AppThemes.Default);
        var behind = picture.GetPixel(99, 80);
        foreach (var token in isUnderError ? ["TextPrimary", "TextSecondary", "AccentSecondaryText", "DangerText"] : new[] { "TextPrimary", "TextSecondary", "AccentSecondaryText" })
        {
            var ratio = DAORework.Core.Looks.Contrast.Ratio(LookAppearance.ToLook(colors, token), new LookColor(behind.Red, behind.Green, behind.Blue));
            Assert.True(ratio >= 4.45, $"{token}: {ratio:0.00}."); // Within the rounding of one shade.
        }

        Assert.Equal(new SKColor(240, 240, 230), picture.GetPixel(195, 80));
    }

    [AvaloniaFact]
    public void ADimPicture_IsDrawnWhole()
    {
        var (_, backdrop) = Show(Of(8, 64, HeaderLayerPlace.Middle, Whole(8, new SKColor(12, 12, 14))), 8);

        Assert.Equal(1, backdrop.Strength);
    }

    [AvaloniaTheory]
    [InlineData(1.5)]
    [InlineData(2)]
    public void OnAScaledScreen_ARepeatHasNoLineWhereItMeets(double scaling)
    {
        var (window, backdrop) = Show(Of(33, 64, HeaderLayerPlace.Far, Whole(33, _dim)), 300);
        backdrop.WordsEnd = -200;
        window.SetRenderScaling(scaling);
        Motion.SetIsOn(window, true);
        Step(backdrop, 200);
        using var picture = Capture(window, $"scaled-{scaling}");

        Assert.All(Enumerable.Range(0, picture.Width), x => Assert.Equal(_dim, picture.GetPixel(x, picture.Height - 20)));
    }

    private static HeaderPicture Of(int width, int height, HeaderLayerPlace place, byte[] drawn) => new(width, height, [TimeSpan.FromSeconds(1)], [new(place, [drawn])]);

    private static HeaderPicture Frames(int[] milliseconds, params byte[][] drawn) =>
        new(drawn[0].Length / 4 / 64, 64, [.. milliseconds.Select(time => TimeSpan.FromMilliseconds(time))], [new(HeaderLayerPlace.Middle, [.. drawn.Select(frame => (ReadOnlyMemory<byte>?)frame)])]);

    private static byte[] Whole(int width, SKColor color) => Paint(width, 64, _ => color);

    private static byte[] Column(int width, int height, int at, SKColor color) => Paint(width, height, x => x == at ? color : SKColors.Transparent);

    private static byte[] Paint(int width, int height, Func<int, SKColor> colorAt) =>
        [.. Enumerable.Range(0, width * height).Select(i => colorAt(i % width)).SelectMany(color => new[] { color.Red, color.Green, color.Blue, color.Alpha })];

    private static int[] Columns(Window window)
    {
        using var picture = Capture(window, "columns");
        return [.. Enumerable.Range(0, picture.Width).Where(x => picture.GetPixel(x, 80).Red > 150)];
    }

    private static SKBitmap Capture(Window window, string name) => SKBitmap.Decode(Screenshots.Save(window, $"p2.11-15-{name}"));

    private static (Window Window, OwnHeaderBackdrop Backdrop) Show(HeaderPicture picture, double width, AppTheme? theme = null)
    {
        theme ??= AppThemes.Default;
        Switcher.Apply(theme);
        var backdrop = new OwnHeaderBackdrop { Picture = picture, Look = Avalonia.Application.Current!.Resources[HeaderLook.Key] as HeaderLook, WordsEnd = -200 };
        var surface = new SolidColorBrush((Color)Switcher.DictionaryOf(theme)[ThemeTokens.ColorKey("Surface")]!);
        var window = new Window { Width = width, Height = 104, Content = new Border { Background = surface, Child = backdrop } };
        window.Show();
        return (window, backdrop);
    }

    private static void Step(OwnHeaderBackdrop backdrop, int times)
    {
        for (var i = 0; i < times; i++)
        {
            backdrop.Step(HeaderBackdrop.FrameTime);
        }
    }
}
