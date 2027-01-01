using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Themes;
using DAORework.App.Views;
using SkiaSharp;
using Xunit;

namespace DAORework.App.Tests.Themes;

/// <summary>
/// The emblems and small icons (ADR-0067 §9), held to the art pass's bar (§10): each reads where it shows, in every look and
/// at every scale, no two are taken for each other, and red is an error's alone.
/// </summary>
public sealed class KitDrawingTests : IDisposable
{
    private const int Room = 4;

    // Every drawing in the App, with what colours it: the class it is given, or the words of a tab, open or not.
    private static readonly (string Mask, string[] Tints)[] _shown =
    [
        .. new[] { "home", "mods", "fixes", "saves", "history", "settings" }.Select(name => ($"emblem-{name}@20", new[] { "Heading", "TextSecondary" })),
        .. new[] { "fixes", "saves", "history", "settings" }.Select(name => ($"emblem-{name}@32", new[] { "Heading" })),
        ("icon-info@16", ["AccentText"]),
        ("icon-warning@16", ["Warning"]),
        ("icon-error@16", ["DangerText"]),
        ("icon-ok@16", ["Success"]),
        ("icon-lock@16", ["TextSecondary"]),
        ("icon-undo@16", ["TextPrimary"]),
        .. NextStepIcons.All.Values.Distinct().Select(icon => (icon.Mask, new[] { icon.Class switch { "Info" => "AccentText", "Muted" => "TextSecondary", var name => name } })),
    ];

    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes;

    public void Dispose() => Switcher.Apply(AppThemes.Default);

    [AvaloniaTheory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public void EachDrawing_Reads_AndOnlyAnErrorIsRed(double scale)
    {
        foreach (var theme in AppThemes.All)
        {
            Switcher.Apply(theme);
            foreach (var (mask, tint) in _shown.SelectMany(shown => shown.Tints.Select(tint => (shown.Mask, tint))))
            {
                using var drawn = Draw(mask, tint, scale);
                using var lines = Draw(mask, tint, scale, ornament: 0);
                var (surface, color) = (ColorOf("Surface"), ColorOf(tint));
                var stencil = Pixels(lines).Where(at => ColorMath.Apart(lines.GetPixel(at.X, at.Y), surface) >= 10).ToList();
                var needed = Math.Min(3, ColorMath.Contrast(color, surface) * 0.98);
                var reach = Math.Max(1, (int)Math.Round(scale));

                var ink = Pixels(drawn).Where(at => ColorMath.Contrast(drawn.GetPixel(at.X, at.Y), surface) >= needed).ToList();
                var lined = ink.Count(at => Near(lines, at, reach).Any(pixel => ColorMath.Apart(pixel, surface) >= 10)) / (double)Math.Max(1, ink.Count);
                var reads = stencil.Count(at => Near(drawn, at, reach).Any(pixel => ColorMath.Contrast(pixel, surface) >= needed)) / (double)stencil.Count;
                var red = Pixels(drawn).Count(at => ColorMath.IsRed(drawn.GetPixel(at.X, at.Y))) / (double)stencil.Count;

                var where = $"{mask} in {tint}, {theme.Name} at {scale:0.0}";
                Assert.True(stencil.Count > 20 * scale * scale, $"{where} has hardly any lines: {stencil.Count} pixels.");
                Assert.True(reads >= 0.9, $"{where} shows along {reads:P0} of its lines.");
                Assert.True(lined >= 0.9, $"{where} has lines along {lined:P0} of its mask, so a plain look shows less of it.");
                Assert.True(mask.StartsWith("icon-error", StringComparison.Ordinal) ? red > 0.2 : red <= 0.05, $"{where} is red over {red:P0} of it.");
            }
        }
    }

    [AvaloniaFact]
    public void NoTwo_AreTakenForEachOther()
    {
        foreach (var size in _shown.GroupBy(shown => shown.Mask.Split('@')[1]))
        {
            var names = size.Select(shown => shown.Mask).ToList();
            var shapes = names.ToDictionary(name => name, Shape);
            foreach (var (one, other) in names.SelectMany((one, i) => names.Skip(i + 1).Select(other => (one, other))))
            {
                var shared = shapes[one].Zip(shapes[other], Math.Min).Sum() / (double)shapes[one].Zip(shapes[other], Math.Max).Sum();
                var mayBeRound = one is "icon-info@16" && other is "icon-error@16"; // Told apart by colour and word too (§10).
                Assert.True(shared < 0.5 || mayBeRound, $"{one} and {other} share {shared:P0} of their ink.");
            }
        }
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData(0d)]
    public void GivenALargerSize_ItFillsIt(double? ornament)
    {
        using var drawn = Draw("emblem-history@32", "Heading", 1, ornament, shown: 52);
        var rows = Pixels(drawn).Where(at => ColorMath.Contrast(drawn.GetPixel(at.X, at.Y), ColorOf("Surface")) >= 3).Select(at => at.Y).ToList();

        Assert.True(rows.Max() - rows.Min() > 40, $"The hourglass is {rows.Max() - rows.Min()} tall in 52."); // About 30 in 32.
    }

    [AvaloniaTheory]
    [InlineData("Ok", "Success")]
    [InlineData("Info", "AccentText")]
    [InlineData("Warning", "Warning")]
    [InlineData("Error", "DangerText")]
    [InlineData("Muted", "TextSecondary")]
    [InlineData("PageTitle", "Heading")]
    public void ItsClass_SaysItsColour(string name, string token)
    {
        foreach (var theme in AppThemes.All)
        {
            Switcher.Apply(theme);
            var drawing = new KitDrawing { Mask = "icon-ok@16", Classes = { name } };
            var window = new Window { Content = drawing };
            window.Show();
            var color = Solid(drawing.Tint);
            window.Close();

            Assert.Equal(ColorOf(token), new SKColor(color.R, color.G, color.B));
        }
    }

    [AvaloniaFact]
    public void GivenAnotherName_APlainLookDrawsThatOne()
    {
        Switcher.Apply(AppThemes.Korcari);
        var drawing = new KitDrawing { Mask = "icon-ok@16", Foreground = Brushes.White };
        var window = new Window { Content = drawing, Width = 40, Height = 40 };
        window.Show();
        using var first = Frame(window);
        drawing.Mask = "icon-lock@16";
        using var second = Frame(window);
        window.Close();

        Assert.NotEqual(first.Bytes, second.Bytes);
    }

    [AvaloniaTheory]
    [InlineData("Witch of the Wilds")]
    [InlineData("Korcari")]
    public void ATab_HasItsEmblemInItsWordsColour_AndAScreenReaderReadsTheWordAlone(string look)
    {
        Switcher.Apply(AppThemes.All.Single(theme => theme.Name == look));
        var tabs = new TabControl { Items = { Tab("Home"), Tab("Mods"), new TabItem { Header = "Plain" } }, SelectedIndex = 1 };
        var window = new Window { Content = tabs, Width = 500, Height = 200 };
        window.Show();
        var emblems = tabs.GetRealizedContainers().Select(tab => tab.GetVisualDescendants().OfType<KitDrawing>().Single()).ToList();
        var words = tabs.GetRealizedContainers().Select(tab => tab.GetVisualDescendants().OfType<TextBlock>().Single()).ToList();

        Assert.All(emblems.Zip(words), pair => Assert.Equal(Solid(pair.Second.Foreground), Solid(pair.First.Tint)));
        Assert.NotEqual(Solid(emblems[0].Tint), Solid(emblems[1].Tint)); // The open one's stands out.
        Assert.Equal([true, true, false], emblems.Select(emblem => emblem.IsEffectivelyVisible));
        Assert.True(Left(emblems[0], window) + 20 < Left(words[0], window), "The emblem isn't left of its word.");
        Assert.Equal(Left(words[2], window), Left(tabs.GetRealizedContainers().Last(), window) + ((TabItem)tabs.Items[2]!).Padding.Left); // No gap for none.
        Assert.Equal(["Home", "Mods", "Plain"], tabs.GetRealizedContainers().Select(tab => ControlAutomationPeer.CreatePeerForElement(tab).GetName()));
        Assert.All(emblems, emblem => Assert.False(ControlAutomationPeer.CreatePeerForElement(emblem).IsControlElement()));

        window.MouseMove(new(Left(words[0], window) + 5, 25));
        Assert.Equal(Solid(words[0].Foreground), Solid(emblems[0].Tint));
        var open = Solid(words[1].Foreground);
        tabs.IsEnabled = false; // As they are while a change runs: they fade, and the open one keeps its colour.
        Assert.Equal((open, 0.55), (Solid(words[1].Foreground), tabs.GetRealizedContainers().First().Opacity));
        Assert.All(emblems.Zip(words), pair => Assert.Equal(Solid(pair.Second.Foreground), Solid(pair.First.Tint)));
        window.Close();
    }

    private static TabItem Tab(string word) => new() { Header = word, Icon = $"emblem-{word.ToLowerInvariant()}@20" };

    private static double Left(Control control, Window window) => control.TranslatePoint(default, window)!.Value.X;

    private static Color Solid(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    private static SKColor ColorOf(string token)
    {
        Assert.True(Avalonia.Application.Current!.TryGetResource($"{token}Brush", Avalonia.Application.Current.ActualThemeVariant, out var brush));
        var color = Solid((IBrush)brush!);
        return new SKColor(color.R, color.G, color.B);
    }

    // The drawing alone on a card's surface, with a little room round it.
    private static SKBitmap Draw(string mask, string tint, double scale, double? ornament = null, int? shown = null)
    {
        var size = shown ?? int.Parse(mask.Split('@')[1], System.Globalization.CultureInfo.InvariantCulture);
        var drawing = new KitDrawing { Mask = mask };
        if (shown is not null)
        {
            (drawing.Width, drawing.Height) = (size, size);
        }

        drawing.Bind(KitDrawing.ForegroundProperty, drawing.GetResourceObservable($"{tint}Brush"));
        if (ornament is { } shows)
        {
            drawing.Ornament = shows;
        }

        var ground = new Border { Child = drawing };
        ground.Bind(Border.BackgroundProperty, ground.GetResourceObservable("SurfaceBrush"));
        var window = new Window { Content = ground, Width = size + (2 * Room), Height = size + (2 * Room) };
        window.Show();
        window.SetRenderScaling(scale);
        var picture = Frame(window);
        window.Close();
        return picture;
    }

    private static SKBitmap Frame(Window window)
    {
        using var frame = window.CaptureRenderedFrame() ?? throw new InvalidOperationException("No frame was rendered.");
        using var saved = new MemoryStream();
        frame.Save(saved, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        return SKBitmap.Decode(saved.ToArray());
    }

    private static IEnumerable<(int X, int Y)> Pixels(SKBitmap picture) =>
        Enumerable.Range(0, picture.Height).SelectMany(y => Enumerable.Range(0, picture.Width).Select(x => (x, y)));

    private static IEnumerable<SKColor> Near(SKBitmap picture, (int X, int Y) at, int reach) =>
        from y in Enumerable.Range(at.Y - reach, (2 * reach) + 1)
        from x in Enumerable.Range(at.X - reach, (2 * reach) + 1)
        where x >= 0 && y >= 0 && x < picture.Width && y < picture.Height
        select picture.GetPixel(x, y);

    private static List<int> Shape(string mask)
    {
        var (name, size) = (mask.Split('@')[0], int.Parse(mask.Split('@')[1], System.Globalization.CultureInfo.InvariantCulture));
        using var stream = Avalonia.Platform.AssetLoader.Open(new Uri($"avares://DAORework.App/Assets/Ornaments/{name}@{size}@2x.png"));
        using var picture = SKBitmap.Decode(stream);
        return Pixels(picture).Select(at => (int)picture.GetPixel(at.X, at.Y).Alpha).ToList();
    }
}
