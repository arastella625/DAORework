using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Mods;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>
/// Home's headline mark (ADR-0052 §5, P2.10-08): our own art, tinted by the look's token, shaded in every look but a
/// plain one, which draws the bare mark flat (§6). Saves Home in each look, as an art PR shows (§7).
/// </summary>
public sealed class HomeMarkScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public HomeMarkScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.

    public void Dispose()
    {
        Switcher.Apply(AppThemes.Default);
        _host.Dispose();
    }

    [AvaloniaFact]
    public async Task OneThingFirst_ShowsTheSignpost_InTheAccent_InEveryLook()
    {
        var window = await OpenHomeAsync();

        foreach (var look in AppThemes.All)
        {
            Switcher.Apply(look);
            window.UpdateLayout();
            var mark = Find<TintedMask>(window, "HeadlineMark");
            var plain = look == AppThemes.Korcari;

            Assert.True(mark.IsEffectivelyVisible && mark.Bounds.Width > 0, "The mark isn't on screen.");
            Assert.Equal("mark-shield-one-thing-first-signpost", mark.Mark);
            Assert.NotNull(mark.Source); // The App carries the mask, so it was found.
            Assert.Equal(plain, mark.Flat);
            Assert.True(window.TryFindResource("AccentTextBrush", window.ActualThemeVariant, out var accent));
            Assert.Equal(((ISolidColorBrush)accent!).Color, ((ISolidColorBrush)mark.Brush!).Color);
            Screenshots.Save(window, $"p2.10-08-home-{look.Id}");
        }
    }

    [AvaloniaFact]
    public async Task AtTheSmallestWindow_TheLongestTitleAndEveryStep_AreReadWhole()
    {
        var window = await OpenHomeAsync();
        (window.Width, window.Height) = (window.MinWidth, window.MinHeight);
        var ready = NextMoves.For(new NextMoveFacts(true, false, false, 0, 1, 1));
        var title = Find<TextBlock>(window, "HeadlineTitle");
        title.SetCurrentValue(TextBlock.TextProperty, HomeHeadlines.For(ready, new GameCheck(0, ModsElsewhere: true)).Title);
        Dispatcher.UIThread.RunJobs(); // The new size reaches the layout through the dispatcher.
        window.UpdateLayout();

        Assert.Equal(window.MinWidth, window.ClientSize.Width);
        Assert.Equal("Ready to play, without your mods", title.Text);
        Assert.True(title.TextLayout.Width <= title.Bounds.Width + 1, $"The title needs {title.TextLayout.Width}, and has {title.Bounds.Width}.");
        var steps = Find<ItemsControl>(window, "FirstSteps");
        var shown = steps.GetRealizedContainers().ToArray();
        Assert.NotEmpty(shown);
        Assert.All(shown, step => Assert.True(step.TranslatePoint(new Point(step.Bounds.Width, 0), steps)!.Value.X <= steps.Bounds.Width + 1, "A step is cut off."));
        Screenshots.Save(window, "p2.10-08-home-narrow");
    }

    [AvaloniaFact]
    public void EveryMark_IsFoundAndTinted_InEveryLook()
    {
        var sheet = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Margin = new Thickness(16) };
        foreach (var (mark, tint) in HeadlineMarks.All.Values)
        {
            sheet.Children.Add(new TintedMask { Mark = mark, Tint = tint, Size = HeadlineMarks.Size, Width = HeadlineMarks.Size, Height = HeadlineMarks.Size });
        }

        var window = new Window { Content = sheet, SizeToContent = SizeToContent.WidthAndHeight };
        window.Show();
        foreach (var look in AppThemes.All)
        {
            Switcher.Apply(look);
            window.UpdateLayout();

            Assert.All(sheet.Children.Cast<TintedMask>(), mark => Assert.True(mark is { Source: not null, Brush: not null }, $"{mark.Mark} has no picture or no {mark.Tint}Brush."));
            Screenshots.Save(window, $"p2.10-08-marks-{look.Id}");
        }

        window.Close();
    }

    private static T Find<T>(Window window, string name)
        where T : Control =>
        window.GetVisualDescendants().OfType<T>().Single(control => control.Name == name);

    private async Task<MainWindow> OpenHomeAsync()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await viewModel.CheckingGame;
        Assert.Equal("One thing first", viewModel.Home.Card.Title); // The seeded install's hand-placed mods.
        await viewModel.Home.Guide.SkipCommand.ExecuteAsync(null); // The guide stands in the headline's place until then.
        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        window.UpdateLayout();
        return window;
    }
}
