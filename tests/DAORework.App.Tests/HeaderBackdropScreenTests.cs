using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>The backdrop in the real window (ADR-0058): behind the header only, as the look and the pages change.</summary>
public sealed class HeaderBackdropScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public HeaderBackdropScreenTests()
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
    public async Task EachLook_ShowsItsOwnWorld_BehindTheHeader()
    {
        var (window, _) = await _scenario.OpenAsync();
        var backdrop = Backdrop(window);
        foreach (var theme in AppThemes.All)
        {
            Switcher.Apply(theme);
            window.UpdateLayout();
            Screenshots.Save(window, $"p2.11-03-window-{theme.Id}");

            Assert.Equal(theme == AppThemes.Korcari, backdrop.Scene is null);
        }

        Assert.Equal(window.Bounds.Width, backdrop.Bounds.Width);
        Assert.False(backdrop.IsDrifting); // The tests' Windows has its animations off.
    }

    [AvaloniaFact]
    public async Task ItHoldsWhileHomesPictureMoves_AndDriftsOnTheOtherPages()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel) = await _scenario.OpenAsync();
        await viewModel.CheckingGame;
        await viewModel.Home.Guide.SkipCommand.ExecuteAsync(null); // The guide stands in the headline's place until then.
        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        window.UpdateLayout();
        var backdrop = Backdrop(window);
        Assert.Equal(1, Motion.GetClipsPlaying(backdrop));
        for (var frame = 0; frame < 11; frame++)
        {
            backdrop.Step();
        }

        Assert.False(backdrop.IsDrifting);

        viewModel.SelectedPage = MainWindowViewModel.ModsPage;
        window.UpdateLayout();
        Assert.Equal(0, Motion.GetClipsPlaying(backdrop));
        Assert.True(backdrop.IsDrifting);
    }

    [AvaloniaFact]
    public async Task AnErrorInTheHeader_QuietsTheBand_UntilItClears()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var backdrop = Backdrop(window);
        Assert.False(backdrop.IsUnderError);

        viewModel.Profiles.NewProfileName = @"D:\"; // Not a name a profile can have.
        await viewModel.Profiles.CreateProfileCommand.ExecuteAsync(null);
        window.UpdateLayout();
        Screenshots.Save(window, "p2.11-03-window-error");
        Assert.True(viewModel.Profiles.IsError);
        Assert.True(backdrop.IsUnderError);

        viewModel.Profiles.NewProfileName = "Second";
        await viewModel.Profiles.CreateProfileCommand.ExecuteAsync(null);
        Assert.False(backdrop.IsUnderError);

        viewModel.Launch.IsError = true; // Play's own line.
        Assert.True(backdrop.IsUnderError);
    }

    private static HeaderBackdrop Backdrop(Window window) => window.GetVisualDescendants().OfType<HeaderBackdrop>().Single(backdrop => backdrop.Name == "HeaderBackdrop"); // Not a look's tile.
}
