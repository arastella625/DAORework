using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Transformation;

namespace DAORework.App.Themes;

/// <summary>
/// Makes room for the window kit's controls (ADR-0067 §6 and §7) in a look with ornaments: Fluent's own lines and jewels
/// go clear, as the kit draws them instead, and what is pressed darkens. A plain look, such as <i>Korcari</i>, draws no
/// masks and keeps every one of Fluent's, so its controls stay as they were.
/// </summary>
internal static class KitControlResources
{
    /// <summary>How strongly a plain look's own drawing shows: 1, or 0 where the kit draws it.</summary>
    public const string PlainOpacity = nameof(PlainOpacity);

    private const double Pressed = 0.78; // How much of a fill is left while it is pressed (Art Pass 30c).

    // Fluent names a brush for each state after the one at rest.
    private static readonly string[] _states = [string.Empty, "PointerOver", "Pressed", "Disabled"];

    private static readonly string[] _cleared =
    [
        "ButtonBorderBrush", "AccentButtonBorderBrush", "ToggleButtonBorderBrush", "ToggleButtonBorderBrushChecked",
        "TextControlBorderBrush", "ComboBoxBorderBrush", "ComboBoxDropDownGlyphForeground",
        "CheckBoxCheckBackgroundStrokeUnchecked", "CheckBoxCheckBackgroundStrokeChecked",
        "CheckBoxCheckGlyphForegroundUnchecked", "CheckBoxCheckGlyphForegroundChecked",
        "RadioButtonOuterEllipseStroke", "RadioButtonOuterEllipseCheckedStroke", "RadioButtonCheckGlyphFill", "RadioButtonCheckGlyphStroke",
        "ScrollBarThumbFill",
    ];

    private static readonly string[] _clearedOnce =
    [
        "TextControlBorderBrushFocused", "ComboBoxBackgroundBorderBrushFocused", "ComboBoxDropDownGlyphForegroundFocused",
        "ComboBoxDropDownGlyphForegroundFocusedPressed", "ScrollBarPanningThumbBackground", "ScrollBarThumbBackgroundColor",
        "TabItemHeaderSelectedPipeFill",
    ];

    // A box or a ring is a hole in the card, whatever is in it.
    private static readonly string[] _hollow =
    [
        "CheckBoxCheckBackgroundFillUnchecked", "CheckBoxCheckBackgroundFillChecked",
        "RadioButtonOuterEllipseFill", "RadioButtonOuterEllipseCheckedFill",
    ];

    private static readonly (string Key, string Token)[] _pressed =
    [
        ("ButtonBackgroundPressed", "SurfaceRaised"), ("ToggleButtonBackgroundPressed", "SurfaceRaised"),
        ("AccentButtonBackgroundPressed", "Accent"), ("ToggleButtonBackgroundCheckedPressed", "Accent"),
        ("ComboBoxBackgroundPressed", "Background"), ("CheckBoxCheckBackgroundFillUncheckedPressed", "Background"),
        ("CheckBoxCheckBackgroundFillCheckedPressed", "Background"), ("RadioButtonOuterEllipseFillPressed", "Background"),
        ("RadioButtonOuterEllipseCheckedFillPressed", "Background"),
    ];

    public static void Add(ResourceDictionary theme, bool isPlain)
    {
        // A line our own styles give a control: the token in a plain look, and nothing where the kit draws it.
        foreach (var token in new[] { "Heading", "FocusGlow", "BorderStrong", "Danger", "DangerText" })
        {
            theme[$"Plain{token}Brush"] = isPlain ? theme[ThemeTokens.BrushKey(token)] : Brushes.Transparent;
        }

        if (isPlain)
        {
            KeepLines(theme);
        }
        else
        {
            MakeRoom(theme);
        }
    }

    private static void KeepLines(ResourceDictionary theme)
    {
        theme[PlainOpacity] = 1d;
        theme["FieldRingBrush"] = Brushes.Transparent; // Fluent thickens a field's own line for the keyboard.
        theme["AccentButtonBackgroundPressed"] = Darker(theme, "Accent"); // Fluent shows these three pressed only by shrinking them.
        theme["DangerPressedBrush"] = Darker(theme, "Danger");
        theme["SwitchPressedBrush"] = theme[ThemeTokens.BrushKey("SurfaceRaised")];
        theme["RingBrush"] = theme[ThemeTokens.BrushKey("TextPrimary")]; // As Fluent's.
        theme["RingMargin"] = default(Thickness);
        theme["RingRadius"] = default(CornerRadius);
        theme["ProgressHeight"] = 4d;
        theme["ProgressInset"] = default(Thickness);
    }

    private static void MakeRoom(ResourceDictionary theme)
    {
        theme[PlainOpacity] = 0d;
        theme["FieldRingBrush"] = theme["RingBrush"] = theme[ThemeTokens.BrushKey("FocusGlow")];
        theme["DangerPressedBrush"] = Darker(theme, "Danger");
        theme["SwitchPressedBrush"] = theme[ThemeTokens.BrushKey("Background")]; // Its groove turns instead.
        theme["RingMargin"] = new Thickness(-4); // 2 px of it, 2 px clear of the edge.
        theme["RingRadius"] = new CornerRadius(6);
        theme["ProgressHeight"] = 8d;
        theme["ProgressInset"] = new Thickness(2);
        foreach (var key in _cleared.SelectMany(key => _states.Select(state => key + state)).Concat(_clearedOnce))
        {
            theme[key] = Brushes.Transparent;
        }

        foreach (var key in _hollow.SelectMany(key => _states.Select(state => key + state)))
        {
            theme[key] = theme[ThemeTokens.BrushKey("Background")];
        }

        foreach (var (key, token) in _pressed)
        {
            theme[key] = Darker(theme, token);
        }

        foreach (var state in new[] { string.Empty, "PointerOver", "Pressed" })
        {
            theme["TabItemHeaderForegroundSelected" + state] = theme[ThemeTokens.BrushKey("Heading")];
        }

        theme["ButtonRuleShadow"] = default(BoxShadows); // The kit's rules are drawn.
        theme["VerticalSmallScrollThumbScaleTransform"] = TransformOperations.Identity; // Fluent squeezes a resting thumb to a line.
    }

    private static SolidColorBrush Darker(ResourceDictionary theme, string token)
    {
        var color = ThemeResources.ColorOf(theme, token);
        return new SolidColorBrush(Color.FromRgb((byte)(color.R * Pressed), (byte)(color.G * Pressed), (byte)(color.B * Pressed)));
    }
}
