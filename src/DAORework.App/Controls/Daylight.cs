using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace DAORework.App.Controls;

/// <summary>
/// A round light in a theme brush that fades towards its edge, behind <i>Play</i>'s opening doors (ADR-0066 §2): our own
/// drawing, so every look colours it.
/// </summary>
public sealed class Daylight : Control
{
    public static readonly StyledProperty<IBrush?> BrushProperty = AvaloniaProperty.Register<Daylight, IBrush?>(nameof(Brush));

    private static readonly RadialGradientBrush _fade = new()
    {
        GradientStops =
        {
            new GradientStop(new Color(153, 0, 0, 0), 0),
            new GradientStop(new Color(36, 0, 0, 0), 0.3),
            new GradientStop(new Color(0, 0, 0, 0), 0.62),
        },
    };

    static Daylight()
    {
        AffectsRender<Daylight>(BrushProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<Daylight>(false);
    }

    public IBrush? Brush
    {
        get => GetValue(BrushProperty);
        set => SetValue(BrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Brush is { } brush)
        {
            var bounds = new Rect(Bounds.Size);
            using (context.PushOpacityMask(_fade, bounds))
            {
                context.FillRectangle(brush, bounds);
            }
        }
    }
}
