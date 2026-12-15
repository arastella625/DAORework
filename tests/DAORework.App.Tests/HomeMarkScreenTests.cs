using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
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
        var (window, viewModel) = await _scenario.OpenAsync();
        await viewModel.CheckingGame;
        Assert.Equal("One thing first", viewModel.Home.Card.Title); // The seeded install's hand-placed mods.
        await viewModel.Home.Guide.SkipCommand.ExecuteAsync(null); // The guide stands in the headline's place until then.
        viewModel.SelectedPage = MainWindowViewModel.HomePage;

        foreach (var look in AppThemes.All)
        {
            Switcher.Apply(look);
            window.UpdateLayout();
            var mark = window.GetVisualDescendants().OfType<TintedMask>().Single(control => control.Name == "HeadlineMark");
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
}
