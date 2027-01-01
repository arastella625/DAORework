using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using DAORework.App.Controls;
using DAORework.App.Themes;
using SkiaSharp;
using Xunit;

namespace DAORework.App.Tests.Themes;

/// <summary>
/// ADR-0057: a mark's arrival plays once for each new mark and ends on its still, then its loop if it has one; the still
/// wins wherever motion is off and in a plain look. Steps through the frames by hand, as the timer would.
/// </summary>
public sealed class MarkMotionTests : IDisposable
{
    private const string Lantern = "mark-shield-ready-lantern";
    private const string Signpost = "mark-shield-one-thing-first-signpost";

    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.

    public void Dispose() => Switcher.Apply(AppThemes.Default);

    [AvaloniaFact]
    public void ALantern_IsLitOnce_ThenBurns()
    {
        var (window, mark) = Show(Lantern);
        Assert.Equal((19, 0d), (Frames(mark), mark.Player.Frame.X));

        mark.Player.Step();
        Assert.Equal(96, mark.Player.Frame.X);
        Step(mark, 18);

        Assert.Equal((48, 0d), (Frames(mark), mark.Player.Frame.X)); // Its arrival is over, and the flame's loop begins.
        Step(mark, 48);
        Assert.Equal((48, 0d), (Frames(mark), mark.Player.Frame.X)); // Round again.
        Assert.True(mark.Player.IsPlaying);
        window.Close();
        Assert.Null(mark.Player.Strip); // Nothing is held, or ticking, once it is off screen.
        Assert.False(mark.Player.IsPlaying);
    }

    [AvaloniaFact]
    public async Task TheTimer_TurnsTheFrames_TwelveASecond()
    {
        var (window, mark) = Show(Lantern);
        Assert.Equal(TimeSpan.FromSeconds(1 / 12d), ClipPlayer.FrameTime);

        var waited = Stopwatch.StartNew();
        while (mark.Player.Frame.X < 2 * 96 && waited.Elapsed < TimeSpan.FromSeconds(20))
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        Assert.InRange(mark.Player.Frame.X, 2 * 96, 18 * 96);
        Assert.True(waited.Elapsed > ClipPlayer.FrameTime, $"Two frames in {waited.ElapsedMilliseconds} ms.");
        window.Close();
    }

    [AvaloniaFact]
    public void OnAScaledScreen_TheClipIsTheTwoTimesCopy()
    {
        var (window, mark) = Show(Lantern);
        window.SetRenderScaling(1.5);

        Assert.Equal(new PixelSize(48 * 192, 192), mark.Player.Strip!.PixelSize);
        window.Close();
    }

    [AvaloniaFact]
    public void AStripIsFreed_AsSoonAsItStops()
    {
        var (window, mark) = Show(Lantern);
        var strip = mark.Player.Strip!;
        Motion.SetIsOn(window, false);

        Assert.ThrowsAny<Exception>(() => strip.PixelSize); // Not when .NET next collects.
        window.CaptureRenderedFrame()?.Dispose(); // The still is drawn after it.
        window.Close();
    }

    [AvaloniaFact]
    public void AMarkWithNoLoop_RestsOnItsStill_AndShownAgainStaysThere()
    {
        var (window, mark) = Show(Signpost);
        Step(mark, 19);
        Assert.Null(mark.Player.Strip);

        window.Content = null;
        window.Content = mark;
        Assert.Null(mark.Player.Strip); // The same headline, shown again.

        mark.Mark = null; // While the game is checked again.
        mark.Mark = Signpost;
        Assert.Null(mark.Player.Strip);

        mark.Mark = Lantern;
        Assert.Equal(19, Frames(mark)); // A new one.
        window.Close();
    }

    [AvaloniaFact]
    public void WithMotionOff_OrInAPlainLook_ItIsTheStill()
    {
        var (window, mark) = Show(Lantern, motion: false);
        Assert.Null(mark.Player.Strip);

        Motion.SetIsOn(window, true);
        Assert.NotNull(mark.Player.Strip);

        Motion.SetIsOn(window, false);
        Assert.Null(mark.Player.Strip);

        Motion.SetIsOn(window, true);
        Assert.Equal(48, Frames(mark)); // It was already lit, so it burns.

        Switcher.Apply(AppThemes.Korcari);
        Assert.Null(mark.Player.Strip);
        Assert.True(mark.Flat);
        window.Close();
    }

    [AvaloniaFact]
    public void AMarkThatIsntAskedToMove_OrHasNoClip_IsTheStill()
    {
        var (window, mark) = Show(Lantern, moves: false);
        Assert.Null(mark.Player.Strip);

        mark.Moves = true;
        mark.Mark = "mark-shield-welcome-open-door"; // Its clip is drawn for its full-width card (P2.11-13).
        Assert.NotNull(mark.Source);
        Assert.Null(mark.Player.Strip);
        window.Close();
    }

    [AvaloniaFact]
    public void TheFramesAreDrawn_AndComeToRestOnTheStill()
    {
        var film = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(8) };
        var window = new Window { Content = film, SizeToContent = SizeToContent.WidthAndHeight };
        Motion.SetIsOn(window, true);
        foreach (var name in new[] { Lantern, Signpost })
        {
            film.Children.Add(Of(name, moves: false));
            for (var frame = 0; frame <= 18; frame += 3)
            {
                film.Children.Add(Of(name, moves: true));
            }
        }

        window.Show();
        for (var i = 0; i < film.Children.Count; i++)
        {
            StepTo((TintedMask)film.Children[i], Math.Max(0, (i % 8) - 1) * 3);
        }

        using var drawn = SKBitmap.Decode(Screenshots.Save(window, "p2.11-02-arrivals"));
        window.Close();
        foreach (var still in new[] { 0, 8 })
        {
            var apart = Enumerable.Range(1, 7).Select(frame => Apart(drawn, still, still + frame)).ToArray();
            Assert.True(apart.Max() > 1, $"Nothing would be seen to move: {string.Join(", ", apart)}.");
            Assert.True(apart[^1] < apart.Max() / 4, $"It wouldn't come to rest on its still: {string.Join(", ", apart)}.");
        }
    }

    private static (Window Window, TintedMask Mark) Show(string name, bool motion = true, bool moves = true)
    {
        var mark = Of(name, moves);
        var window = new Window { Width = 160, Height = 160, Content = mark };
        Motion.SetIsOn(window, motion);
        window.Show();
        return (window, mark);
    }

    private static TintedMask Of(string name, bool moves) =>
        new() { Size = 96, Width = 96, Height = 96, Tint = "Success", Mark = name, Moves = moves };

    // How far apart two pictures of the film are, on average, in levels of green.
    private static double Apart(SKBitmap film, int one, int other)
    {
        double sum = 0;
        for (var x = 0; x < 96; x++)
        {
            for (var y = 8; y < 104; y++)
            {
                sum += Math.Abs(film.GetPixel(8 + (one * 104) + x, y).Green - film.GetPixel(8 + (other * 104) + x, y).Green);
            }
        }

        return sum / (96 * 96);
    }

    private static int Frames(TintedMask mark) => (int)(mark.Player.Strip!.Size.Width / 96);

    // Not a number of steps: on a busy PC the real timer may have turned some frames by now.
    private static void StepTo(TintedMask mark, int frame)
    {
        while (mark.Player.Strip is { PixelSize.Width: 19 * 96 } && mark.Player.Frame.X < frame * 96)
        {
            mark.Player.Step();
        }
    }

    private static void Step(TintedMask mark, int times)
    {
        for (var i = 0; i < times; i++)
        {
            mark.Player.Step();
        }
    }
}
