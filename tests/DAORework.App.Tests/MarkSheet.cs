using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using DAORework.App.Controls;
using DAORework.App.Themes;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>
/// Our own masks side by side at their real size, tinted as the window tints them, saved in every look: the sheet an art
/// PR shows (ADR-0052 §7). It leaves the last look applied, so the test that uses it puts the default back.
/// </summary>
internal static class MarkSheet
{
    public static void SaveInEveryLook(string name, IEnumerable<(string Mark, int Size, string Tint)> marks)
    {
        var sheet = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Margin = new Thickness(16) };
        foreach (var (mark, size, tint) in marks)
        {
            sheet.Children.Add(new TintedMask { Mark = mark, Tint = tint, Size = size, Width = size, Height = size });
        }

        var window = new Window { Content = sheet, SizeToContent = SizeToContent.WidthAndHeight };
        window.Show();
        foreach (var look in AppThemes.All)
        {
            ((App)Avalonia.Application.Current!).Themes.Apply(look); // The headless host runs App.
            window.UpdateLayout();

            Assert.All(sheet.Children.Cast<TintedMask>(), mark => Assert.True(mark is { Source: not null, Brush: not null }, $"{mark.Mark} has no picture or no {mark.Tint}Brush."));
            Screenshots.Save(window, $"{name}-{look.Id}");
        }

        window.Close();
    }
}
