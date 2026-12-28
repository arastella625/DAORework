using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using DAORework.App.Themes;

namespace DAORework.App.Controls;

/// <summary>
/// The books on the guide's bookcase (ADR-0072 §4, amended): one for each mod, side by side from the top left until the
/// case is full. It's drawn behind the bookcase's picture and at its size, so the frame and the arches stand in front.
/// A book's size and colour come from its mod's id, so it stays the same book wherever it moves, and the colours are the
/// look's own.
/// </summary>
public sealed class ShelvedBooks : Control
{
    public static readonly StyledProperty<IReadOnlyList<string>?> IdsProperty = AvaloniaProperty.Register<ShelvedBooks, IReadOnlyList<string>?>(nameof(Ids));

    // The bookcase's picture is 240 across at twice its size, and these are its openings: two bays by four shelves.
    private const double Drawn = 240;
    private const double BayWidth = 51;
    private const double UnderArch = 6; // How far in the top shelf's books start and end, or the arch hides the first one.
    private static readonly double[] _bays = [67, 125];
    private static readonly double[] _shelves = [95, 132, 169, 206];

    static ShelvedBooks()
    {
        AffectsRender<ShelvedBooks>(IdsProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<ShelvedBooks>(false);
    }

    public ShelvedBooks()
    {
        ActualThemeVariantChanged += (_, _) => InvalidateVisual(); // Another look.
        ResourcesChanged += (_, _) => InvalidateVisual(); // The player's own, as its colours are changed.
    }

    /// <summary>Gets the theme tokens the books are bound in: not Danger, which is for danger alone, nor Heading, the case's own.</summary>
    public static IReadOnlyList<string> Bindings { get; } = ["Accent", "AccentSecondary", "EmphasisStart", "TextSecondary", "AccentText", "AccentSecondaryText"];

    /// <summary>Gets or sets the mods' ids, in the order they stand.</summary>
    public IReadOnlyList<string>? Ids
    {
        get => GetValue(IdsProperty);
        set => SetValue(IdsProperty, value);
    }

    /// <summary>Stands a book for each id, as many as fit, in the picture's own measure, with which of the bindings it has.</summary>
    public static IReadOnlyList<(Rect Book, int Binding)> Stand(IReadOnlyList<string> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var books = new List<(Rect Book, int Binding)>();
        foreach (var shelf in _shelves)
        {
            var margin = shelf == _shelves[0] ? UnderArch : 1;
            foreach (var bay in _bays)
            {
                for (var x = bay + margin; books.Count < ids.Count; x = books[^1].Book.Right)
                {
                    var number = NumberOf(ids[books.Count]);
                    var size = new Size(6 + (number % 3), 20 + (((number / 3) % 4) * 2));
                    if (x + size.Width > bay + BayWidth - margin + 1)
                    {
                        break;
                    }

                    books.Add((new Rect(new Point(x, shelf - size.Height), size), (int)((number / 12) % (uint)Bindings.Count)));
                }
            }
        }

        return books;
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Ids is not { Count: > 0 } ids || ColorOf("Heading") is not { } gilt)
        {
            return;
        }

        var bands = new SolidColorBrush(gilt, 0.8).ToImmutable();
        var light = new SolidColorBrush(Colors.White, 0.22).ToImmutable();
        var shade = new SolidColorBrush(Colors.Black, 0.45).ToImmutable();
        var dim = new SolidColorBrush(Colors.Black, 0.2).ToImmutable();
        using (context.PushTransform(Matrix.CreateScale(Bounds.Width / Drawn, Bounds.Height / Drawn)))
        {
            foreach (var (book, binding) in Stand(ids))
            {
                if (ColorOf(Bindings[binding]) is not { } color)
                {
                    continue;
                }

                context.FillRectangle(new SolidColorBrush(color).ToImmutable(), book);
                context.FillRectangle(dim, book); // Inside the case, out of the light.
                context.FillRectangle(light, book.WithWidth(1));
                context.FillRectangle(shade, new Rect(book.Right - 1, book.Y, 1, book.Height));
                context.FillRectangle(bands, new Rect(book.X + 1, book.Y + 3, book.Width - 2, 1));
                context.FillRectangle(bands, new Rect(book.X + 1, book.Bottom - 5, book.Width - 2, 1));
            }
        }
    }

    // The same each time DAORework starts, which a string's own hash code isn't (this is FNV-1a).
    private static uint NumberOf(string id) => id.Aggregate(2166136261u, (number, letter) => unchecked((number ^ letter) * 16777619u)) >> 8;

    private Color? ColorOf(string token) => this.TryFindResource(ThemeTokens.ColorKey(token), ActualThemeVariant, out var value) && value is Color color ? color : null;
}
