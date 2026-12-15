using System.Globalization;
using Avalonia;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;

namespace DAORework.App.Controls;

/// <summary>
/// A page's emblem or a small icon (ADR-0067 §9), such as <c>emblem-mods@20</c> or <c>icon-warning@16</c>, as big as its
/// name says and in the colour of the words it stands with, unless it is given its own. A plain look draws the same
/// drawing as crisp lines. It has no name of its own, so a screen reader reads the word beside it alone.
/// </summary>
public sealed class KitDrawing : KitPiece
{
    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<KitDrawing>();

    private DrawnLines? _lines;

    static KitDrawing()
    {
        AffectsMeasure<KitDrawing>(MaskProperty);
        HorizontalAlignmentProperty.OverrideDefaultValue<KitDrawing>(HorizontalAlignment.Center);
        VerticalAlignmentProperty.OverrideDefaultValue<KitDrawing>(VerticalAlignment.Center);
    }

    public KitDrawing()
    {
        Bind(TintProperty, this.GetObservable(ForegroundProperty));
        Bind(HairlineProperty, this.GetObservable(ForegroundProperty));
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>Gets a value indicating whether it is firm, and it is: its wire is mostly soft edge, and the art pass drew and measured it so (ADR-0067 §10).</summary>
    protected override bool IsFirm => true;

    private int Size => Mask?.Split('@') is [_, var size] ? int.Parse(size, CultureInfo.InvariantCulture) : 0;

    protected override Size MeasureOverride(Size availableSize) => new(Size, Size);

    protected override void DrawMask(DrawingContext context, int size) => Place(context, null, default);

    protected override void DrawHairline(DrawingContext context, IBrush brush, double thickness)
    {
        ArgumentNullException.ThrowIfNull(context);
        _lines ??= DrawnLines.Find(Mask?.Split('@')[0] ?? string.Empty);
        if (_lines is not null)
        {
            using (context.PushTransform(Matrix.CreateScale((double)Size / _lines.Grid, (double)Size / _lines.Grid)))
            {
                _lines.Draw(context, brush);
            }
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == MaskProperty)
        {
            _lines = null;
        }
    }
}
