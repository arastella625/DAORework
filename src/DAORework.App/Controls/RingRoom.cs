using Avalonia.Controls;

namespace DAORework.App.Controls;

/// <summary>
/// Scrolls the keyboard's ring into view with the control it is round. Avalonia scrolls only as far as the control's own
/// edge, and the ring stands past it (ADR-0067 §7), so tabbing down a page left its bottom out of sight.
/// </summary>
internal static class RingRoom
{
    private const double Past = 4; // As RingMargin.

    public static void Keep() =>
        Control.RequestBringIntoViewEvent.AddClassHandler<Control>((control, asked) =>
        {
            if (control.Focusable && asked.TargetObject == control)
            {
                asked.TargetRect = asked.TargetRect.Inflate(Past);
            }
        });
}
