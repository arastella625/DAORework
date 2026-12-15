using Avalonia;
using Avalonia.Media;

namespace DAORework.App.Controls;

/// <summary>
/// A bar of the window's kit at any length (ADR-0067 §6): its two ends as drawn, and between them one period, repeated
/// whole: the scrollbar's thumb, drawn <see cref="IsDown"/>, and the groove round a progress band. Its mask is three times
/// as long as it is wide. A plain look draws the control's own bar instead.
/// </summary>
public sealed class ThreeSlice : KitPiece
{
    public static readonly StyledProperty<bool> IsDownProperty = AvaloniaProperty.Register<ThreeSlice, bool>(nameof(IsDown));

    /// <summary>Gets or sets a value indicating whether it runs down the window, as its mask is drawn, not across.</summary>
    public bool IsDown
    {
        get => GetValue(IsDownProperty);
        set => SetValue(IsDownProperty, value);
    }

    protected override void DrawMask(DrawingContext context, int size)
    {
        var end = (IsDown ? Bounds.Height : Bounds.Width) - size;
        var period = new Rect(At(size), At(end) + new Point(IsDown ? size : 0, IsDown ? 0 : size));
        Place(context, Cut(0), At(0));
        Place(context, Cut(2), At(end));
        Repeat(context, Cut(1), period, IsDown);

        Point At(double along) => IsDown ? new Point(0, along) : new Point(along, 0);
        PixelRect Cut(int part) => new(IsDown ? 0 : part * size, IsDown ? part * size : 0, size, size);
    }

    protected override void DrawHairline(DrawingContext context, IBrush brush, double thickness)
    {
        // The control's own bar shows instead.
    }
}
