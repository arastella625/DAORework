using Avalonia;
using Avalonia.Layout;
using Avalonia.Media;

namespace DAORework.App.Controls;

/// <summary>
/// An edge of the window's kit (ADR-0067 §3): its whole mask, repeated across its width. It is as tall as the size in the
/// mask's name. A plain look's hairline runs along its bottom, or its middle when it stands in the middle.
/// </summary>
public sealed class RepeatedEdge : KitPiece
{
    protected override void DrawMask(DrawingContext context, int size) =>
        Repeat(context, null, new Rect(0, 0, Bounds.Width, size), down: false);

    protected override void DrawHairline(DrawingContext context, IBrush brush, double thickness)
    {
        ArgumentNullException.ThrowIfNull(context);
        var top = VerticalAlignment == VerticalAlignment.Center ? Math.Floor((Bounds.Height - thickness) / 2) : Bounds.Height - thickness;
        context.FillRectangle(brush, new Rect(0, top, Bounds.Width, thickness));
    }
}
