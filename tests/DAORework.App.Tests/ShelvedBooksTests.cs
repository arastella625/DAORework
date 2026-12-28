using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using DAORework.App.Controls;
using DAORework.App.Themes;
using SkiaSharp;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>The books on the guide's bookcase (ADR-0072 §4, amended 2026-12-28).</summary>
public sealed class ShelvedBooksTests : IDisposable
{
    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.

    public void Dispose() => Switcher.Apply(AppThemes.Default);

    [AvaloniaFact]
    public void EachModIsABook_SideBySide_FromTheTopLeft()
    {
        var books = ShelvedBooks.Stand(Ids(6)).Select(book => book.Book).ToList();

        Assert.Equal(6, books.Count);
        Assert.Equal(73, books[0].X); // Clear of the arch.
        Assert.All(books.Zip(books.Skip(1)), pair => Assert.True(pair.Second.X >= pair.First.Right));
        Assert.All(books, book => Assert.Equal(95, book.Bottom)); // All on the top shelf.
        Assert.Empty(ShelvedBooks.Stand([]));
    }

    [AvaloniaFact]
    public void AFullCase_TakesNoMore_AndEveryBookIsInsideAnOpening()
    {
        var books = ShelvedBooks.Stand(Ids(500)).Select(book => book.Book).ToList();

        Assert.InRange(books.Count, 45, 64);
        Assert.Equal([95, 132, 169, 206], books.Select(book => book.Bottom).Distinct());
        Assert.All(books, book => Assert.True((book.X >= 67 && book.Right <= 118) || (book.X >= 125 && book.Right <= 176)));
        Assert.All(books, book => Assert.InRange(book.Height, 20, 26)); // Under the shelf above.
    }

    [AvaloniaFact]
    public void AMod_KeepsItsBook_WhereverItMoves()
    {
        var alone = ShelvedBooks.Stand(["hair-pack-1a2b"])[0];
        var last = ShelvedBooks.Stand([.. Ids(9), "hair-pack-1a2b"])[^1];

        Assert.Equal((alone.Book.Size, alone.Binding), (last.Book.Size, last.Binding));
    }

    [AvaloniaFact]
    public void TheBooksArentAllAlike()
    {
        var books = ShelvedBooks.Stand(Ids(500));

        Assert.Equal(6, books.Select(book => book.Binding).Distinct().Count());
        Assert.True(books.Select(book => book.Book.Size).Distinct().Count() > 6);
    }

    [AvaloniaTheory]
    [InlineData("witch-of-the-wilds")]
    [InlineData("the-fade")]
    [InlineData("blood-and-shadow")]
    public void EachLook_DrawsTheBooks_InItsOwnColours(string look)
    {
        Switcher.Apply(AppThemes.Korcari);
        var cases = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal };
        foreach (var count in new[] { 1, 6, 137 })
        {
            cases.Children.Add(new Panel
            {
                Children =
                {
                    new ShelvedBooks { Width = 168, Height = 168, Ids = Ids(count) },
                    new TintedMask { Width = 168, Height = 168, Mark = "place-no-mods-yet-empty-bookcase", Size = 120, Tint = "Heading" },
                },
            });
        }

        var window = new Window { Width = 520, Height = 168, Content = cases };
        window.Show();
        window.UpdateLayout();
        window.CaptureRenderedFrame()?.Dispose();

        Switcher.Apply(AppThemes.All.Single(theme => theme.Id == look)); // While it's open, so it's drawn again.
        window.UpdateLayout();

        using var drawn = SKBitmap.Decode(Screenshots.Save(window, $"guide-books-{look}"));
        var (book, binding) = ShelvedBooks.Stand(Ids(1))[0];
        var first = At(book.Center);
        var colour = Switcher.DictionaryOf(Switcher.Current)[ThemeTokens.ColorKey(ShelvedBooks.Bindings[binding])];
        var expected = Assert.IsType<Color>(colour);
        Assert.InRange(first.Red, (expected.R * 0.8) - 3, (expected.R * 0.8) + 3); // A fifth darker, inside the case.
        Assert.InRange(first.Green, (expected.G * 0.8) - 3, (expected.G * 0.8) + 3);
        Assert.InRange(first.Blue, (expected.B * 0.8) - 3, (expected.B * 0.8) + 3);
        Assert.Equal(drawn.GetPixel(1, 1), At(new Point(150, 195))); // The last shelf is bare, with one mod.

        SKColor At(Point point) => drawn.GetPixel((int)(point.X * 168 / 240), (int)(point.Y * 168 / 240));
    }

    private static List<string> Ids(int count) => [.. Enumerable.Range(1, count).Select(number => $"mod-{number}-{number * 7919:x8}")];
}
