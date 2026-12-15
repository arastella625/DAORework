using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using SkiaSharp;

namespace DAORework.App.Tests.Themes;

/// <summary>What a person can do to a control, or have done to it, as ADR-0067 §7 names its states.</summary>
public enum ControlState
{
    Rest,
    PointedAt,
    Pressed,
    Keyboard,
    Disabled,
}

/// <summary>Each of the window's controls, put in a state by the pointer or the keyboard themselves, and drawn.</summary>
internal static class ControlSamples
{
    private const int Width = 220;
    private const int Height = 90;

    private static readonly Dictionary<string, Func<Control>> _makers = new()
    {
        ["main button"] = () => Button("Play", "accent"),
        ["plain button"] = () => Button("Create"),
        ["danger button"] = () => Button("Delete", "danger"),
        ["toggle button"] = () => new Avalonia.Controls.Primitives.ToggleButton { Content = "Show details" },
        ["text field"] = () => new TextBox { Text = "A name", Width = 130 },
        ["number field"] = () => new NumericUpDown { Value = 3, Width = 140 },
        ["dropdown"] = () => new ComboBox { ItemsSource = new[] { "Default" }, SelectedIndex = 0, Width = 130 },
        ["switch, off"] = () => Button("Off", "switch"),
        ["switch, on"] = () => Button("On", "switch", "on"),
        ["check box, off"] = () => new CheckBox { Content = "Off" },
        ["check box, on"] = () => new CheckBox { Content = "On", IsChecked = true },
        ["radio button, off"] = () => new RadioButton { Content = "Off" },
        ["radio button, on"] = () => new RadioButton { Content = "On", IsChecked = true },
    };

    public static IEnumerable<string> Names => _makers.Keys;

    /// <summary>Draws the control alone on a card's surface, with room round it for its glow and its ring.</summary>
    /// <returns>The picture and where in it the control is: a switch's groove, or a check box's or radio button's box, alone.</returns>
    public static (SKBitmap Picture, Rect Place, Rect All) Draw(string name, ControlState state, bool iron, double scale = 1)
    {
        var control = Create(name);
        control.HorizontalAlignment = HorizontalAlignment.Left;
        control.VerticalAlignment = VerticalAlignment.Top;
        control.Margin = new Thickness(24);
        var ground = new Border { Child = control };
        ground.Classes.Set("iron", iron);
        ground.Bind(Border.BackgroundProperty, ground.GetResourceObservable("SurfaceBrush"));
        var window = new Window { Content = ground, Width = Width, Height = Height };
        window.Show();
        window.SetRenderScaling(scale);

        var place = PlaceOf(name, control.Bounds);
        Enter(window, control, state, place.Center);
        using var frame = window.CaptureRenderedFrame() ?? throw new InvalidOperationException("No frame was rendered.");
        using var saved = new MemoryStream();
        frame.Save(saved, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        window.MouseMove(default);
        window.Close();
        return (SKBitmap.Decode(saved.ToArray()), place, control.Bounds);
    }

    public static Control Create(string name) => _makers[name]();

    private static Rect PlaceOf(string name, Rect bounds)
    {
        var size = name.Split(' ')[0] switch
        {
            "switch," => new Size(48, 26),
            "check" or "radio" => new Size(20, 20),
            _ => bounds.Size,
        };
        return new Rect(bounds.X, bounds.Y + ((bounds.Height - size.Height) / 2), size.Width, size.Height);
    }

    private static void Enter(Window window, Control control, ControlState state, Point middle)
    {
        switch (state)
        {
            case ControlState.PointedAt:
                window.MouseMove(middle);
                break;
            case ControlState.Pressed:
                window.MouseMove(middle);
                window.MouseDown(middle, MouseButton.Left);
                break;
            case ControlState.Keyboard:
                control.Focus(NavigationMethod.Tab);
                break;
            case ControlState.Disabled:
                control.IsEnabled = false;
                break;
        }
    }

    private static Button Button(string content, params string[] classes)
    {
        var button = new Button { Content = content };
        button.Classes.AddRange(classes);
        return button;
    }
}
