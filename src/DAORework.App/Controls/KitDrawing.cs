using System.Globalization;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;

namespace DAORework.App.Controls;

/// <summary>
/// A page's emblem or a small icon (ADR-0067 §9), such as <c>emblem-mods@20</c> or <c>icon-warning@16</c>, as big as its
/// name says, or larger where it is given a size, and in the colour of the words it stands with, unless it is given its own. A plain look draws the same
/// drawing as crisp lines. Unless it is given a name, as a check mark that says <i>found</i> is, a screen reader reads the
/// word beside it alone.
/// </summary>
public sealed class KitDrawing : KitPiece
{
    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<KitDrawing>();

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

    /// <summary>Gets how many of the mask's pixels make one of the window's: its larger copy where it is shown larger, too.</summary>
    protected override int Density => Enlarged > 1 ? 2 : base.Density;

    private double Enlarged => Size > 0 ? Math.Max(1, Bounds.Width / Size) : 1;

    private int Size => Mask?.Split('@') is [_, var size] ? int.Parse(size, CultureInfo.InvariantCulture) : 0;

    protected override AutomationPeer OnCreateAutomationPeer() => new KitDrawingAutomationPeer(this);

    protected override Size MeasureOverride(Size availableSize) => new(Size, Size);

    protected override void DrawMask(DrawingContext context, int size)
    {
        ArgumentNullException.ThrowIfNull(context);
        using (context.PushTransform(Matrix.CreateScale(Enlarged, Enlarged)))
        {
            Place(context, null, default);
        }
    }

    protected override void DrawHairline(DrawingContext context, IBrush brush, double thickness)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (DrawnLines.Find(Mask?.Split('@')[0] ?? string.Empty) is { } lines)
        {
            using (context.PushTransform(Matrix.CreateScale(Enlarged * Size / lines.Grid, Enlarged * Size / lines.Grid)))
            {
                lines.Draw(context, brush);
            }
        }
    }
}
