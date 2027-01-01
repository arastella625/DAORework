using Avalonia;
using Avalonia.Media;

namespace DAORework.App.Controls;

/// <summary>
/// A frame of the window's kit at any size (ADR-0067 §3): its four corners as drawn, and between them one period of each
/// edge, repeated. Its mask is three corners wide and tall: corner, period, corner. The middle is left empty.
/// </summary>
public sealed class NineSliceFrame : KitPiece
{
    protected override void DrawMask(DrawingContext context, int size)
    {
        var (right, bottom) = (Bounds.Width - size, Bounds.Height - size);
        Place(context, Cut(0, 0), default);
        Place(context, Cut(2, 0), new Point(right, 0));
        Place(context, Cut(0, 2), new Point(0, bottom));
        Place(context, Cut(2, 2), new Point(right, bottom));

        Repeat(context, Cut(1, 0), new Rect(size, 0, right - size, size), down: false);
        Repeat(context, Cut(1, 2), new Rect(size, bottom, right - size, size), down: false);
        Repeat(context, Cut(0, 1), new Rect(0, size, size, bottom - size), down: true);
        Repeat(context, Cut(2, 1), new Rect(right, size, size, bottom - size), down: true);

        PixelRect Cut(int column, int row) => new(column * size, row * size, size, size);
    }

    protected override void DrawHairline(DrawingContext context, IBrush brush, double thickness)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.DrawRectangle(new Pen(brush, thickness), new Rect(Bounds.Size).Deflate(thickness / 2));
    }
}
