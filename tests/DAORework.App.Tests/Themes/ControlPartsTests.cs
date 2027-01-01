using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Themes;
using Xunit;

namespace DAORework.App.Tests.Themes;

/// <summary>What Fluent's templates did, which the kit's own, put in their place (P2.11-05), have to go on doing.</summary>
public sealed class ControlPartsTests : IDisposable
{
    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes;

    public void Dispose() => Switcher.Apply(AppThemes.Default);

    [AvaloniaTheory]
    [InlineData("text field")]
    [InlineData("number field")]
    public void OverAField_ThePointerIsAnIBeam(string name)
    {
        var field = ControlSamples.Create(name);
        var window = Show(field);
        var text = Part<TextPresenter>(field, "PART_TextPresenter");

        var past = text.TranslatePoint(new Point(text.Bounds.Width - 4, text.Bounds.Height / 2), window)!.Value; // Past the words.
        Assert.Equal(nameof(StandardCursorType.Ibeam), ((InputElement)window.InputHitTest(past)!).Cursor?.ToString());
        window.Close();
    }

    [AvaloniaFact]
    public void AnEmptyFieldAndDropdown_SayWhatGoesInThem()
    {
        var field = new TextBox { PlaceholderText = "Search your mods", SelectionBrush = Brushes.Gold };
        var box = new ComboBox { PlaceholderText = "Pick one", ItemsSource = new[] { "Default" }, MaxDropDownHeight = 100 };
        var window = Show(new StackPanel { Children = { field, box } });
        var (hint, pick) = (Part<TextBlock>(field, "PART_Placeholder"), Part<TextBlock>(box, "PlaceholderTextBlock"));

        Assert.Equal(("Search your mods", true), (hint.Text, hint.IsEffectivelyVisible));
        Assert.Equal(("Pick one", true), (pick.Text, pick.IsEffectivelyVisible));
        Assert.Same(Brushes.Gold, Part<TextPresenter>(field, "PART_TextPresenter").SelectionBrush);
        Assert.Equal(100, box.GetVisualDescendants().OfType<Popup>().Single().MaxHeight);

        (field.Text, box.SelectedIndex) = ("Hair", 0);
        Assert.Equal((false, false), (hint.IsVisible, pick.IsVisible));
        window.Close();
    }

    [AvaloniaFact]
    public void ASwitchsGem_IsLeftWhenOff_AndRightWhenOn()
    {
        Assert.Equal(4, GemOf("switch, off"));
        Assert.Equal(48 - 4 - 18, GemOf("switch, on"));

        static double GemOf(string name)
        {
            var control = ControlSamples.Create(name);
            var window = Show(control);
            var left = Part<KitImage>(control, "Gem").Bounds.X;
            window.Close();
            return left;
        }
    }

    [AvaloniaFact]
    public void TheProgressBand_FillsInsideItsGroove_AndShowsThatItWaits()
    {
        var bar = new ProgressBar { Value = 50, Width = 200 };
        var window = Show(bar);
        var fill = Part<Border>(bar, "PART_Indicator");
        Assert.Equal(new Rect(2, 2, (200 - 4) / 2, 4), new Rect(fill.TranslatePoint(default, bar)!.Value, fill.Bounds.Size));
        Assert.Equal(0, Part<Panel>(bar, "IndeterminateRoot").Opacity);

        bar.IsIndeterminate = true;
        window.UpdateLayout();
        Assert.Equal(1, Part<Panel>(bar, "IndeterminateRoot").Opacity);
        var moving = Part<Border>(bar, "IndeterminateProgressBarIndicator");
        Assert.True(moving.IsEffectivelyVisible && moving.Bounds.Width > 0, "Nothing moves along it.");
        Assert.Equal(0, Part<Panel>(bar, "DeterminateRoot").Opacity);
        window.Close();
    }

    /// <summary>A press shows by more than the edge's turn: in <i>Korcari</i>, which draws none, the fill is all there is.</summary>
    [AvaloniaTheory]
    [InlineData("main button")]
    [InlineData("danger button")]
    public void AFilledButton_DarkensWhenPressed_InEveryLook(string name)
    {
        foreach (var theme in AppThemes.All)
        {
            Switcher.Apply(theme);
            var button = ControlSamples.Create(name);
            var window = Show(button);
            var face = Part<ContentPresenter>(button, "PART_ContentPresenter");
            var middle = button.TranslatePoint(new Rect(button.Bounds.Size).Center, window)!.Value;
            window.MouseMove(middle);
            var pointedAt = ((ISolidColorBrush)face.Background!).Color;
            window.MouseDown(middle, MouseButton.Left);
            var pressed = ((ISolidColorBrush)face.Background!).Color;
            window.Close();

            Assert.True(pressed.R + pressed.G + pressed.B < 0.85 * (pointedAt.R + pointedAt.G + pointedAt.B), $"In {theme.Name} it goes from {pointedAt} to {pressed}.");
        }
    }

    /// <summary>The space bar presses what the keyboard is on, which lights its edge: the press puts that out too.</summary>
    [AvaloniaTheory]
    [InlineData("plain button", "Edge", "Heading")]
    [InlineData("switch, off", "Groove", "BorderStrong")]
    public void PressedWithTheSpaceBar_ItsEdgeGoesBackToItsRestingColour(string name, string part, string token)
    {
        var control = ControlSamples.Create(name);
        var window = Show(control);
        var edge = Part<KitPiece>(control, part);
        control.Focus(NavigationMethod.Tab);
        Assert.Equal(ColorOf("FocusGlow"), ((ISolidColorBrush)edge.Tint!).Color);

        window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
        Assert.Equal(ColorOf(token), ((ISolidColorBrush)edge.Tint!).Color);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheScrollbarsRod_TurnsWhenPressed_FadesWhenItCantBeUsed_AndIsAStrapInIron(bool iron)
    {
        var bar = new ScrollBar { Orientation = Orientation.Vertical, Height = 120, Maximum = 100, ViewportSize = 60, Visibility = ScrollBarVisibility.Visible };
        var ground = new Border { Child = bar };
        ground.Classes.Set("iron", iron);
        var window = Show(ground);
        var rod = bar.GetVisualDescendants().OfType<ThreeSlice>().Single();
        Assert.Equal(iron, bar.GetVisualDescendants().OfType<Rectangle>().Single(shape => shape.Name == "Strap").IsVisible);

        var middle = rod.TranslatePoint(new Rect(rod.Bounds.Size).Center, window)!.Value;
        window.MouseMove(middle);
        window.MouseDown(middle, MouseButton.Left);
        Assert.Equal(-1, rod.RenderTransform!.Value.M11, 0.001);
        window.MouseUp(middle, MouseButton.Left);

        bar.IsEnabled = false;
        Assert.Equal(0.55, Part<Panel>(bar, "Drawn").Opacity);
        window.Close();
    }

    /// <summary>The rod always shows, so what scrolls in a preview has to stop short of it.</summary>
    [AvaloniaFact]
    public void APreviewsWords_StopShortOfTheRod()
    {
        var words = new TextBlock { Text = string.Join(' ', Enumerable.Repeat("words", 200)), TextWrapping = TextWrapping.Wrap };
        var sheet = new Card { Classes = { "sheet" }, Content = new StackPanel { Children = { new ScrollViewer { MaxHeight = 80, Content = words } } } };
        var window = Show(sheet);
        var rod = sheet.GetVisualDescendants().OfType<ThreeSlice>().Single(slice => slice.IsEffectivelyVisible && slice.IsDown);

        var (end, start) = (words.TranslatePoint(new Point(words.Bounds.Width, 0), window)!.Value.X, rod.TranslatePoint(default, window)!.Value.X);
        Assert.True(end + 4 < start, $"The words may go to {end}, and the rod starts at {start}."); // A button's ring too.
        window.Close();
    }

    [AvaloniaFact]
    public void ATabsMarker_IsUnderItsWord_AndTheKeyboardsRingIsRoundBoth()
    {
        var tabs = new TabControl { Margin = new Thickness(20), Items = { new TabItem { Header = "Home" }, new TabItem { Header = "Mods" } } };
        var window = Show(tabs);
        var tab = (TabItem)tabs.Items[0]!;
        var (word, marker) = (Part<ContentPresenter>(tab, "PART_ContentPresenter"), Part<Grid>(tab, "Marker"));

        Assert.True(marker.TranslatePoint(default, tab)!.Value.Y >= word.TranslatePoint(new Point(0, word.Bounds.Height), tab)!.Value.Y, "The marker is over its word.");
        var cut = KeyboardRing.CutOff(window, tab);
        Screenshots.Save(window, "p2.11-05-tab-ring");
        Assert.Empty(cut);
        window.Close();
    }

    /// <summary>Tabbing down a page scrolls as far as the next button's edge, and its ring is past that.</summary>
    [AvaloniaFact]
    public void AButtonScrolledTo_HasItsRingInViewToo()
    {
        var list = new StackPanel { Margin = new Thickness(8), Spacing = 12 };
        list.Children.AddRange(Enumerable.Range(1, 20).Select(number => new Button { Content = $"Mod {number}" }));
        var window = Show(new ScrollViewer { Content = list });

        Assert.Empty(KeyboardRing.CutOff(window, list.Children[12])); // Down to it,
        Assert.Empty(KeyboardRing.CutOff(window, list.Children[4])); // and back up.
        window.Close();
    }

    /// <summary>Trying on look after look lights every piece again in each, and what is kept of them has to stay bounded.</summary>
    [AvaloniaFact]
    public void ThePicturesKept_StayBounded_HoweverManyColoursAreTried()
    {
        var kept = typeof(KitPiece).GetField("_litPixels", BindingFlags.NonPublic | BindingFlags.Static)!;
        var most = (long)typeof(KitPiece).GetField("MostPixels", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!;
        var frame = new NineSliceFrame { Mask = "frame-sheet@24" };
        var window = new Window { Content = frame, Width = 1600, Height = 1200 };
        window.Show();

        var (before, emptied, highest) = (0L, 0, 0L);
        for (var i = 0; i < 160 && emptied < 2; i++)
        {
            frame.Tint = new SolidColorBrush(Color.FromRgb((byte)i, 90, 160));
            window.CaptureRenderedFrame()?.Dispose();
            var now = (long)kept.GetValue(null)!;
            (emptied, highest, before) = (emptied + (now < before ? 1 : 0), Math.Max(highest, now), now);
        }

        window.Close();
        Assert.Equal(2, emptied);
        Assert.InRange(highest, 1, most + (1024 * 1024)); // Past it by no more than one colour's pictures.
    }

    private static T Part<T>(Control control, string name)
        where T : Control => control.GetVisualDescendants().OfType<T>().Single(part => part.Name == name);

    private static Window Show(Control content)
    {
        var window = new Window { Content = content, Width = 400, Height = 200 };
        window.Show();
        window.CaptureRenderedFrame()?.Dispose();
        return window;
    }

    private static Color ColorOf(string token) => ThemeDictionaries.ColorOf(AppThemes.Default, token);
}
