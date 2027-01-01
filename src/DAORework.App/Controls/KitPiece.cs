using System.Globalization;
using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace DAORework.App.Controls;

/// <summary>
/// A piece of the window's kit (ADR-0067): a frame or an edge drawn from one of our masks, tinted by the look's
/// <c>Heading</c>, its repeating part laid in whole periods, eased to fit. A plain look (<c>OrnamentOpacity</c> 0, such as
/// <i>Korcari</i>) gets a hairline in its <c>BorderStrong</c> and no mask. <c>Themes/Styles/Frames.axaml</c> sets the colours.
/// </summary>
public abstract class KitPiece : Control
{
    /// <summary>Defines the mask with the size it was drawn for, as its file is named: <c>frame-card@16</c>.</summary>
    public static readonly StyledProperty<string?> MaskProperty = AvaloniaProperty.Register<KitPiece, string?>(nameof(Mask));

    public static readonly StyledProperty<IBrush?> TintProperty = AvaloniaProperty.Register<KitPiece, IBrush?>(nameof(Tint));

    /// <summary>Defines the brush of the hairline a plain look draws, or null where it has a line of its own, as a control does.</summary>
    public static readonly StyledProperty<IBrush?> HairlineProperty = AvaloniaProperty.Register<KitPiece, IBrush?>(nameof(Hairline));

    /// <summary>Defines whether the look draws ornaments: its <c>OrnamentOpacity</c>, 1 or 0.</summary>
    public static readonly StyledProperty<double> OrnamentProperty = AvaloniaProperty.Register<KitPiece, double>(nameof(Ornament), 1);

    // The most repeats in one strip. A card as tall as a long list takes a few, so no bitmap outgrows a graphics card.
    private const int LongestStrip = 128;

    // 32 MB of pictures, several times what a look needs. Past it they are let go and lit again as they are asked for, so
    // trying on look after look can't fill the memory.
    private const long MostPixels = 8 * 1024 * 1024;

    // Each part of a mask, repeated so many times, in each colour it is drawn in: every card and button shares them. They
    // are let go rather than disposed, as another window may still show one. Only the window's thread draws.
    private static readonly Dictionary<(string Mask, bool Twice, PixelRect? Part, int Times, Color Tint, bool Firm), Bitmap?> _lit = [];

    private static long _litPixels;

    static KitPiece()
    {
        AffectsRender<KitPiece>(MaskProperty, TintProperty, HairlineProperty, OrnamentProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<KitPiece>(false);
    }

    public string? Mask
    {
        get => GetValue(MaskProperty);
        set => SetValue(MaskProperty, value);
    }

    public IBrush? Tint
    {
        get => GetValue(TintProperty);
        set => SetValue(TintProperty, value);
    }

    public IBrush? Hairline
    {
        get => GetValue(HairlineProperty);
        set => SetValue(HairlineProperty, value);
    }

    public double Ornament
    {
        get => GetValue(OrnamentProperty);
        set => SetValue(OrnamentProperty, value);
    }

    // Asked for at each drawing: when it changes, Avalonia draws the whole window again.
    protected double Scaling => TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;

    /// <summary>Gets a value indicating whether its soft edges are drawn firmer, as a thin wire needs.</summary>
    protected virtual bool IsFirm => false;

    /// <summary>Gets how many of the mask's pixels make one of the window's.</summary>
    protected virtual int Density => Scaling > 1 ? 2 : 1;

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Ornament <= 0)
        {
            if (Hairline is { } line)
            {
                DrawHairline(context, line, Math.Max(1, Math.Floor(Scaling)) / Scaling); // Whole pixels, so it stays sharp.
            }
        }
        else if (Mask?.Split('@') is [_, var size])
        {
            DrawMask(context, int.Parse(size, CultureInfo.InvariantCulture));
        }
    }

    /// <param name="context">Where to draw.</param>
    /// <param name="size">The size in the mask's name.</param>
    protected abstract void DrawMask(DrawingContext context, int size);

    protected abstract void DrawHairline(DrawingContext context, IBrush brush, double thickness);

    /// <summary>Draws <paramref name="part"/> of the mask, in the window's pixels, or all of it when null, as it is.</summary>
    protected void Place(DrawingContext context, PixelRect? part, Point at)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Light(part, 1, down: false) is { } lit)
        {
            context.DrawImage(lit, new Rect(at, lit.PixelSize.ToSize(Density)));
        }
    }

    /// <summary>
    /// Lays <paramref name="period"/> of the mask, in the window's pixels, or all of it when null, along
    /// <paramref name="target"/> in whole repeats, eased to fit. They are drawn as one picture: an image a repeat shows a
    /// seam at every join (ADR-0067 §3), and Avalonia makes a tiled brush anew at each drawing, with a gap in every tile
    /// that isn't a whole number of the screen's pixels.
    /// </summary>
    protected void Repeat(DrawingContext context, PixelRect? period, Rect target, bool down)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (target.Width <= 0 || target.Height <= 0 || Light(period, 1, down) is not { PixelSize: var one })
        {
            return;
        }

        var length = down ? target.Height : target.Width;
        var times = (int)Math.Max(1, Math.Round(length * Density / (down ? one.Height : one.Width)));
        for (var done = 0; done < times; done += LongestStrip)
        {
            var count = Math.Min(LongestStrip, times - done);
            var strip = Light(period, (int)BitOperations.RoundUpToPowerOf2((uint)count), down)!;
            var (from, to) = (OnAPixel(length * done / times), done + count == times ? length : OnAPixel(length * (done + count) / times));
            context.DrawImage(
                strip,
                down ? new Rect(0, 0, one.Width, one.Height * count) : new Rect(0, 0, one.Width * count, one.Height),
                down ? new Rect(target.X, target.Y + from, target.Width, to - from) : new Rect(target.X + from, target.Y, to - from, target.Height));
        }
    }

    /// <returns>The nearest place at or before <paramref name="at"/> where one of the screen's pixels begins, so what is put there stays sharp.</returns>
    protected double OnAPixel(double at) => Math.Floor((at * Scaling) + 0.001) / Scaling;

    private Bitmap? Light(PixelRect? part, int times, bool down)
    {
        if (Mask is not { } mask || Tint is not ISolidColorBrush { Color: var tint })
        {
            return null;
        }

        var (density, name) = (Density, mask.Split('@'));
        if (_lit.TryGetValue((mask, density > 1, part, times, tint, IsFirm), out var kept))
        {
            return kept;
        }

        if (_litPixels > MostPixels)
        {
            _lit.Clear();
            _litPixels = 0;
        }

        var whole = LitMask.Draw(name[0], int.Parse(name[1], CultureInfo.InvariantCulture), density > 1, tint, isFirm: IsFirm);
        var lit = whole?.ToBitmap(part is { } cut ? new PixelRect(cut.X * density, cut.Y * density, cut.Width * density, cut.Height * density) : whole.All, times, down);
        _lit[(mask, density > 1, part, times, tint, IsFirm)] = lit;
        _litPixels += lit is null ? 0 : (long)lit.PixelSize.Width * lit.PixelSize.Height;
        return lit;
    }
}
