using System.Globalization;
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

    /// <summary>Defines the brush of the hairline a plain look draws.</summary>
    public static readonly StyledProperty<IBrush?> HairlineProperty = AvaloniaProperty.Register<KitPiece, IBrush?>(nameof(Hairline));

    /// <summary>Defines whether the look draws ornaments: its <c>OrnamentOpacity</c>, 1 or 0.</summary>
    public static readonly StyledProperty<double> OrnamentProperty = AvaloniaProperty.Register<KitPiece, double>(nameof(Ornament), 1);

    // Each part of a mask in the colour it was last asked for: every card shares them. An old one is let go rather than
    // disposed, as another window may still show it; the largest is 9 KB. Only the window's thread draws.
    private static readonly Dictionary<(string Mask, bool Twice, PixelRect? Part), (Color Tint, Bitmap? Lit)> _lit = [];

    private TopLevel? _topLevel;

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

    private double Scaling => _topLevel?.RenderScaling ?? 1;

    // How many of the mask's pixels make one of the window's.
    private int Density => Scaling > 1 ? 2 : 1;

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

    /// <summary>Draws <paramref name="part"/> of the mask, in the window's pixels, as it is.</summary>
    protected void Place(DrawingContext context, PixelRect part, Point at)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Light(part) is { } lit)
        {
            context.DrawImage(lit, new Rect(at, part.Size.ToSize(1)));
        }
    }

    /// <summary>
    /// Lays <paramref name="period"/> of the mask, in the window's pixels, or all of it when null, along
    /// <paramref name="target"/> in whole repeats, eased to fit. One brush tiles them all: an image a repeat shows a seam at every join (ADR-0067 §3). The brush's tile
    /// stays whole pixels, and the transform eases it. The period is a bitmap of its own, as Avalonia misplaces a brush's
    /// SourceRect once it scales the picture too.
    /// </summary>
    protected void Repeat(DrawingContext context, PixelRect? period, Rect target, bool down)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (target.Width <= 0 || target.Height <= 0 || Light(period) is not { } lit)
        {
            return;
        }

        var tile = new Rect(lit.PixelSize.ToSize(Density));
        var (step, length) = down ? (tile.Height, target.Height) : (tile.Width, target.Width);
        var times = Math.Max(1, Math.Round(length / step));
        var eased = length / (times * step);
        var brush = new ImageBrush(lit) { DestinationRect = new RelativeRect(tile, RelativeUnit.Absolute), Stretch = Stretch.Fill, TileMode = TileMode.Tile };
        using (context.PushTransform(Matrix.CreateScale(down ? 1 : eased, down ? eased : 1) * Matrix.CreateTranslation(target.Position)))
        {
            context.FillRectangle(brush, down ? tile.WithHeight(times * step) : tile.WithWidth(times * step));
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel is not null)
        {
            _topLevel.ScalingChanged += OnScalingChanged;
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_topLevel is not null)
        {
            _topLevel.ScalingChanged -= OnScalingChanged;
            _topLevel = null;
        }

        base.OnDetachedFromVisualTree(e);
    }

    private Bitmap? Light(PixelRect? part)
    {
        if (Mask is not { } mask || Tint is not ISolidColorBrush { Color: var tint })
        {
            return null;
        }

        var (density, name) = (Density, mask.Split('@'));
        if (_lit.TryGetValue((mask, density > 1, part), out var kept) && kept.Tint == tint)
        {
            return kept.Lit;
        }

        var whole = LitMask.Draw(name[0], int.Parse(name[1], CultureInfo.InvariantCulture), density > 1, tint);
        var lit = part is { } cut ? whole?.ToBitmap(new PixelRect(cut.X * density, cut.Y * density, cut.Width * density, cut.Height * density)) : whole?.ToBitmap();
        _lit[(mask, density > 1, part)] = (tint, lit);
        return lit;
    }

    private void OnScalingChanged(object? sender, EventArgs e) => InvalidateVisual();
}
