using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Themes;
using SkiaSharp;
using Xunit;

namespace DAORework.App.Tests.Themes;

/// <summary>Which piece of the kit each control wears, and that it follows the frame it is on (ADR-0067 §6).</summary>
public sealed class ControlKitTests : IDisposable
{
    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes;

    public void Dispose() => Switcher.Apply(AppThemes.Default);

    [AvaloniaTheory]
    [InlineData("main button", "button-main-*@8")]
    [InlineData("plain button", "button-*@8")]
    [InlineData("danger button", "button-*@8")]
    [InlineData("toggle button", "button-*@8")]
    [InlineData("text field", "button-*@8")]
    [InlineData("number field", "button-*@8")]
    [InlineData("dropdown", "chevron-*@10 button-*@8")]
    [InlineData("switch, off", "switch-groove-*@26 switch-knob-*@18")]
    [InlineData("check box, off", "check-box-*@20")]
    [InlineData("check box, on", "check-box-*@20 check-tick-*@20")]
    [InlineData("radio button, off", "radio-ring-*@20")]
    [InlineData("radio button, on", "radio-ring-*@20 radio-dot@8")]
    [InlineData("progress band", "progress-*@8")]
    [InlineData("scrollbar", "scroll-thumb-*@8")]
    public void AControl_IsGiltOnACard_AndIronOnASheetOrTheBanner(string name, string masks)
    {
        var banner = new Border();
        banner.Classes.Add("iron");
        var sheet = new Card();
        sheet.Classes.Add("sheet");

        Assert.Equal(masks.Replace("*", "gilt", StringComparison.Ordinal), Worn(new Card(), name));
        Assert.Equal(masks.Replace("*", "iron", StringComparison.Ordinal), Worn(sheet, name));
        Assert.Equal(masks.Replace("*", "iron", StringComparison.Ordinal), Worn(banner, name));
    }

    /// <summary>At rest Fluent squeezes its thumb to a line; ours is a rod at all times, and lights up where it is.</summary>
    [AvaloniaFact]
    public void TheScrollbarsThumb_KeepsItsWidth_AndLightsWhenPointedAt()
    {
        var bar = Bar();
        var window = Show(bar);
        var thumb = bar.GetVisualDescendants().OfType<Thumb>().Single();
        var rod = thumb.GetVisualDescendants().OfType<ThreeSlice>().Single();
        Assert.True(thumb.RenderTransform is null || thumb.RenderTransform.Value.IsIdentity, "The resting thumb is squeezed.");
        Assert.Equal(8, rod.Bounds.Width);
        Assert.Equal(ColorOf("Heading"), TintOf(rod));

        var middle = rod.TranslatePoint(rod.Bounds.WithX(0).WithY(0).Center, window)!.Value;
        window.MouseMove(middle);
        Assert.Equal(ColorOf("FocusGlow"), TintOf(rod));
        Assert.Equal(1, thumb.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "Glow").BoxShadow.Count);

        window.MouseDown(middle, MouseButton.Left);
        Assert.Equal(ColorOf("Heading"), TintOf(rod));
        window.MouseUp(middle, MouseButton.Left);
        window.Close();
    }

    [AvaloniaFact]
    public void TheOpenTab_AloneIsMarked_PastItsWord()
    {
        var tabs = new TabControl { Items = { new TabItem { Header = "Home" }, new TabItem { Header = "Mods" } }, SelectedIndex = 1 };
        var window = Show(tabs);
        var markers = tabs.GetVisualDescendants().OfType<Grid>().Where(grid => grid.Name == "Marker").ToList();
        var word = tabs.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "Mods");

        Assert.Equal([false, true], markers.Select(marker => marker.IsVisible));
        Assert.Equal(["tab-gilt-rule@8", "tab-gilt-knot@8", "tab-gilt-rule@8"], markers[1].Children.Cast<KitPiece>().Select(piece => piece.Mask));
        Assert.Equal(word.Bounds.Width + 16, markers[1].Bounds.Width, 1.5);
        Assert.Equal(ColorOf("Heading"), ((ISolidColorBrush)word.Foreground!).Color);
        window.Close();
    }

    /// <summary>Lit from below, it reads as pushed in. Fluent also shrinks what is pressed, and no state may move (§7).</summary>
    [AvaloniaTheory]
    [InlineData("plain button", "Edge")]
    [InlineData("toggle button", "Edge")]
    [InlineData("switch, on", "Groove")]
    [InlineData("check box, on", "Box")]
    [InlineData("radio button, off", "RadioRing")]
    public void Pressed_TurnsItsEdge_AndMovesNothing(string name, string part)
    {
        var control = ControlSamples.Create(name);
        var window = Show(control);
        var edge = control.GetVisualDescendants().OfType<KitPiece>().Single(piece => piece.Name == part);
        Assert.False(IsTurned(edge), "It is turned at rest.");

        var middle = edge.TranslatePoint(new Rect(edge.Bounds.Size).Center, window)!.Value;
        window.MouseMove(middle);
        window.MouseDown(middle, MouseButton.Left);
        Assert.True(IsTurned(edge), "It isn't turned.");
        Assert.True(control.RenderTransform is null || control.RenderTransform.Value.IsIdentity, "The control moves.");
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData("text field")]
    [InlineData("number field")]
    [InlineData("dropdown")]
    public void AField_IsSunkIn_SoItsEdgeIsAlwaysTurned_InTheQuieterGilt(string name)
    {
        var control = ControlSamples.Create(name);
        var window = Show(control);
        var edge = control.GetVisualDescendants().OfType<NineSliceFrame>().Single(piece => piece.IsEffectivelyVisible);

        Assert.True(IsTurned(edge));
        Assert.Equal(ColorOf("BorderStrong"), TintOf(edge));
        window.Close();
    }

    /// <summary>Its ring is past its edge, where the panel or the list it stands flush in would cut it off.</summary>
    [AvaloniaFact]
    public void AControlFlushInItsPanel_KeepsTheKeyboardsRing()
    {
        var button = ControlSamples.Create("plain button");
        var panel = new UserControl { Content = new ItemsControl { Items = { button } }, Margin = new Thickness(20), HorizontalAlignment = HorizontalAlignment.Left };
        var window = Show(panel);
        using var before = SKBitmap.Decode(Screenshots.Save(window, "p2.11-05-flush"));
        button.Focus(NavigationMethod.Tab);
        using var after = SKBitmap.Decode(Screenshots.Save(window, "p2.11-05-flush"));
        window.Close();

        var (x, y) = (17, 20 + (int)(button.Bounds.Height / 2));
        Assert.True(ColorMath.Contrast(before.GetPixel(x, y), after.GetPixel(x, y)) >= 3, "The ring is cut off.");
    }

    private static string Worn(ContentControl card, string name) => Worn(card, name, control => card.Content = control);

    private static string Worn(Border banner, string name) => Worn(banner, name, control => banner.Child = control);

    private static string Worn(Control host, string name, Action<Control> put)
    {
        Control control = name switch
        {
            "progress band" => new ProgressBar { Value = 40 },
            "scrollbar" => Bar(),
            _ => ControlSamples.Create(name),
        };
        put(control);
        var window = Show(host);
        var worn = control.GetVisualDescendants().OfType<KitPiece>().Where(piece => piece.IsEffectivelyVisible).Select(piece => piece.Mask);
        var masks = string.Join(' ', worn);
        window.Close();
        return masks;
    }

    private static ScrollBar Bar() =>
        new() { Orientation = Orientation.Vertical, Height = 120, Maximum = 100, ViewportSize = 60, Visibility = ScrollBarVisibility.Visible };

    private static Window Show(Control content)
    {
        var window = new Window { Content = content, Width = 400, Height = 200 };
        window.Show();
        window.CaptureRenderedFrame()?.Dispose();
        return window;
    }

    private static bool IsTurned(KitPiece piece) => piece.RenderTransform is { } turn && Math.Abs(turn.Value.M11 + 1) < 0.001;

    private static Color ColorOf(string token) => ThemeDictionaries.ColorOf(AppThemes.Default, token);

    private static Color TintOf(KitPiece piece) => ((ISolidColorBrush)piece.Tint!).Color;
}
