using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using Xunit;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>What the owner's first playtest of the new window on a real game found, on 2026-12-22.</summary>
public sealed class OwnGamePlaytestTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly HomeScenario _home;

    public OwnGamePlaytestTests()
    {
        _home = new HomeScenario(_host);
    }

    public void Dispose()
    {
        FriendlyTimeConverter.Clock = null;
        _host.Dispose();
    }

    [AvaloniaFact]
    public async Task LastChange_StopsSayingJustNow_WhileHomeStaysOpen()
    {
        var clock = new MovingClock();
        FriendlyTimeConverter.Clock = clock;
        var (window, viewModel) = await _home.OpenAsync();
        clock.Now = viewModel.Home.Last.At!.Value;
        var panel = window.GetVisualDescendants().OfType<LastChangePanel>().Single();
        panel.SayWhenAgain();
        Assert.Equal("Just now", Find<TextBlock>(window, "LastChangeWhen").Text);

        clock.Now += TimeSpan.FromMinutes(5);
        panel.SayWhenAgain();

        Assert.Equal("5 minutes ago", Find<TextBlock>(window, "LastChangeWhen").Text);
    }

    [AvaloniaFact]
    public async Task Home_SaysSomethingOnModsNeedsALook_NotThatNothingDoes()
    {
        var (window, viewModel) = await _home.OpenAsync();

        viewModel.Library.Mods.Single(mod => mod.IsActive).CouldBreakQuests = true;
        window.UpdateLayout();

        Assert.Equal("Ready to play", viewModel.Home.Card.Title);
        Assert.EndsWith("Something on Mods needs a look.", viewModel.Home.Card.Sentence, StringComparison.Ordinal);
        Screenshots.Save(window, "home-something-on-mods");
    }

    [AvaloniaFact]
    public async Task Saves_KnowTheProfile_BeforeTheModsAreRead()
    {
        var (_, viewModel) = await _home.OpenAsync();
        await viewModel.SelectProfileAsync(null, TestContext.Current.CancellationToken);
        Assert.Null(viewModel.Saves.ProfileName);

        var selecting = viewModel.SelectProfileAsync("Default", TestContext.Current.CancellationToken);

        Assert.False(selecting.IsCompleted); // The mods are still being read.
        Assert.Equal("Default", viewModel.Saves.ProfileName);
        await selecting;
    }

    [AvaloniaFact]
    public async Task ATileClicked_IsNotRinged_WhenHomeOpensEveryMod()
    {
        var (window, viewModel) = await ModsListScenario.OpenModsAsync(_host);
        var tile = ModsListScenario.Tile(window, ModKindFilter.AddIns);
        var at = tile.TranslatePoint(new Point(tile.Bounds.Width / 2, tile.Bounds.Height / 2), window)!.Value;
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        ModsListScenario.Settle(window);
        Assert.Equal(ModKindFilter.AddIns, viewModel.ModsTab.Filter.Kind);

        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        ModsListScenario.Settle(window);
        await viewModel.Home.OpenCommand.ExecuteAsync(HomeTarget.ModsLibrary);
        ModsListScenario.Settle(window);

        Assert.Equal(ModKindFilter.All, viewModel.ModsTab.Filter.Kind);
        Assert.Empty(ModsListScenario.Picked(window));
        Assert.DoesNotContain(":focus-visible", ModsListScenario.Tile(window, ModKindFilter.AddIns).Classes);
    }

    private sealed class MovingClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
