using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using SkiaSharp;

namespace DAORework.App.Tests.Themes;

/// <summary>Whether the keyboard's ring shows whole where a control really stands: it is past the control's edge, where what scrolls or clips cuts it off.</summary>
internal static class KeyboardRing
{
    private const int Past = 3; // The ring is from 2 to 4 px past the edge.

    /// <returns>The control's sides with no ring, which should be none.</returns>
    public static IReadOnlyList<string> CutOff(Window window, string name)
    {
        var control = window.GetVisualDescendants().OfType<Control>().Single(found => found.Name == name && found.IsEffectivelyVisible);
        return CutOff(window, control);
    }

    /// <returns>The control's sides with no ring, which should be none.</returns>
    public static IReadOnlyList<string> CutOff(Window window, Control control)
    {
        control.BringIntoView(new Rect(control.Bounds.Size).Inflate(Past + 1)); // As a Tab does (FocusScrolling), so focus moves nothing.
        window.UpdateLayout();
        window.FocusManager?.Focus(null);
        using var before = Frame(window);
        control.Focus(NavigationMethod.Tab);
        using var after = Frame(window);

        var place = new Rect(control.TranslatePoint(default, window)!.Value, control.Bounds.Size).Inflate(Past);
        var sides = new Dictionary<string, Point>
        {
            ["left"] = new(place.X, place.Center.Y),
            ["right"] = new(place.Right, place.Center.Y),
            ["top"] = new(place.Center.X, place.Y),
            ["bottom"] = new(place.Center.X, place.Bottom),
        };
        return [.. sides.Where(side => !IsRinged(before, after, side.Value)).Select(side => side.Key)];
    }

    // At a place that may fall between two pixels, the ring is on one of those round it.
    private static bool IsRinged(SKBitmap before, SKBitmap after, Point at) =>
        (from x in new[] { -1, 0, 1 }
         from y in new[] { -1, 0, 1 }
         let pixel = new SKPointI((int)at.X + x, (int)at.Y + y)
         where pixel.X >= 0 && pixel.Y >= 0 && pixel.X < before.Width && pixel.Y < before.Height
         select ColorMath.Contrast(before.GetPixel(pixel.X, pixel.Y), after.GetPixel(pixel.X, pixel.Y))).Any(contrast => contrast >= 3);

    private static SKBitmap Frame(Window window)
    {
        using var frame = window.CaptureRenderedFrame() ?? throw new InvalidOperationException("No frame was rendered.");
        using var saved = new MemoryStream();
        frame.Save(saved, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        return SKBitmap.Decode(saved.ToArray());
    }
}
