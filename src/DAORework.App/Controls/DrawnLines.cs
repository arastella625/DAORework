using System.Globalization;
using Avalonia.Media;

namespace DAORework.App.Controls;

/// <summary>
/// An emblem or a small icon as crisp lines, for the look that draws no masks (ADR-0067 §9). They are
/// <c>Assets/Ornaments/lines.txt</c>, which <c>art/blender/export_lines.py</c> writes from the same drawing the mask is made
/// of: a name, its grid's size, what is drawn as a line and what is filled.
/// </summary>
internal sealed class DrawnLines
{
    private static readonly Lazy<Dictionary<string, string[]>> _all = new(() => Ornaments.ReadLines()
        .Select(line => line.Split('|', StringSplitOptions.TrimEntries))
        .ToDictionary(parts => parts[0].Split(' ')[0], StringComparer.Ordinal));

    private readonly StreamGeometry _strokes;
    private readonly StreamGeometry _fills;

    private DrawnLines(string[] parts)
    {
        Grid = int.Parse(parts[0].Split(' ')[1], CultureInfo.InvariantCulture);
        (_strokes, _fills) = (StreamGeometry.Parse(parts[1]), StreamGeometry.Parse(parts[2]));
    }

    /// <summary>Gets how many pixels across it was drawn on: an emblem 32, an icon 16.</summary>
    public int Grid { get; }

    /// <returns>The drawing called <paramref name="name"/>, such as <c>icon-ok</c>, or null when the App doesn't carry it.</returns>
    public static DrawnLines? Find(string name) => _all.Value.TryGetValue(name, out var parts) ? new DrawnLines(parts) : null;

    /// <summary>Draws it on its grid, in lines as thick as Pass 31 tested them.</summary>
    public void Draw(DrawingContext context, IBrush brush)
    {
        context.DrawGeometry(brush, null, _fills);
        context.DrawGeometry(null, new Pen(brush, Grid == 32 ? 2.4 : 1.5, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), _strokes);
    }
}
