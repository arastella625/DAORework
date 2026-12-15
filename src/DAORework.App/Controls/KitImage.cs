using Avalonia.Media;

namespace DAORework.App.Controls;

/// <summary>
/// A piece of the window's kit drawn whole, at its one size (ADR-0067 §6): a switch's groove and gem, a check box and its
/// tick, a radio button's ring and stone, a dropdown's chevron. A plain look draws the control's own lines instead.
/// </summary>
public sealed class KitImage : KitPiece
{
    protected override void DrawMask(DrawingContext context, int size) => Place(context, null, default);

    protected override void DrawHairline(DrawingContext context, IBrush brush, double thickness)
    {
        // The control's own lines show instead.
    }
}
