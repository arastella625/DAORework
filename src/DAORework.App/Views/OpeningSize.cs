using Avalonia;
using Avalonia.Controls;

namespace DAORework.App.Views;

/// <summary>
/// The size the window opens at: the one it asks for, or less on a screen without the room, as a laptop's at 150%.
/// Windows shows a window taller than the screen with its last line under the taskbar.
/// </summary>
public static class OpeningSize
{
    /// <summary>What Windows puts around the window's own part: its borders, and the title bar above.</summary>
    private const double Borders = 16;
    private const double TitleBarAndBorder = 40;

    /// <summary>Shrinks a window not shown yet to the screen it's about to open on. Its smallest size still holds.</summary>
    public static void FitToScreen(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        if ((window.Screens.ScreenFromWindow(window) ?? window.Screens.Primary) is { } screen)
        {
            (window.Width, window.Height) = Fit(new Size(window.Width, window.Height), screen.WorkingArea.Size, screen.Scaling);
        }
    }

    /// <param name="wanted">The size asked for, before scaling.</param>
    /// <param name="room">The screen without its taskbar, in its own pixels.</param>
    /// <param name="scaling">The screen's scaling: 1.5 at 150%.</param>
    /// <returns>The size to open at, before scaling.</returns>
    public static Size Fit(Size wanted, PixelSize room, double scaling)
    {
        var most = room.ToSize(scaling);
        return new Size(Math.Min(wanted.Width, most.Width - Borders), Math.Min(wanted.Height, most.Height - TitleBarAndBorder));
    }
}
