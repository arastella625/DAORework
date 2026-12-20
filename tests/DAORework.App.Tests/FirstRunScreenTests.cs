using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Tests.Themes;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods;
using Xunit;
using static DAORework.App.Tests.FirstRunScenario;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>The first run (P2.11-13, ADR-0072 §1–§3, §5, §6): <i>Welcome</i>, the Hall and no game found, as a player meets them.</summary>
public sealed class FirstRunScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly FirstRunScenario _scenario;

    public FirstRunScreenTests()
    {
        _scenario = new FirstRunScenario(_host);
    }

    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.

    public void Dispose()
    {
        Switcher.Apply(AppThemes.Default);
        _host.Dispose();
    }

    [AvaloniaFact]
    public async Task Welcome_PlaysItsDoor_AndEachLookItOffers_IsWornWhenPressed()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel) = await _scenario.OpenAsync();

        Assert.Equal(FirstRunStage.Welcome, viewModel.Home.First.Stage);
        Assert.False(Find<Button>(window, "LaunchButton").IsEffectivelyEnabled); // Play waits (ADR-0072 §6).
        var door = Shown<TintedMask>(window, "WelcomeDoor");
        Assert.Equal((FirstRunMarks.Welcome, 128), (door.Mark, door.Size));
        Assert.True(door.Player.IsPlaying);

        var tiles = Shown<ItemsControl>(window, "WelcomeLooks").GetVisualDescendants().OfType<Button>().Where(tile => tile.Name == "LookTile").ToList();
        Assert.Equal(AppThemes.All.Select(look => look.Name), tiles.Select(AutomationProperties.GetName));
        foreach (var (tile, look) in tiles.Zip(AppThemes.All))
        {
            await PressAsync(window, tile, () => viewModel.Settings.Looks.WornId == look.Id);
            Assert.Equal(look, Switcher.Current); // The window changes as it's pressed.
            Assert.Single(Accents(window));
            Assert.Empty(Small(window));
            Screenshots.Save(window, $"p2.11-13-welcome-{look.Id}");
        }

        Assert.Null(Shown<TintedMask>(window, "WelcomeDoor").Player.Strip); // Korcari, pressed last, is stills (§5).
    }

    [AvaloniaFact]
    public async Task TheKeyboard_GoesFromWelcome_ThroughTheHall_ToTheGuide()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel) = await _scenario.OpenAsync();
        var find = Shown<Button>(window, "FindYourGameButton");
        Assert.Empty(KeyboardRing.CutOff(window, find));

        var order = new List<string?>();
        find.Focus(NavigationMethod.Tab);
        for (var tab = 0; tab < 4; tab++)
        {
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            order.Add(AutomationProperties.GetName((Control)window.FocusManager!.GetFocusedElement()!));
        }

        Assert.Equal(AppThemes.All.Select(look => look.Name), order); // The button, then the looks in their order.

        await FindYourGameAsync(window, viewModel);

        var first = viewModel.Home.First;
        Assert.Equal(FirstRunStage.Hall, first.Stage);
        Assert.Equal([1, 2, 3], _scenario.Lit); // One after another…
        Assert.Equal([FirstRunViewModel.Lighting, FirstRunViewModel.Lighting, FirstRunViewModel.Lighting], _scenario.Waits); // …each in its time.
        Assert.Equal(("All set", "Start the guide"), (first.HallTitle, first.HallButton));
        Assert.Equal(["Your game, found", "Your saves and mods, found", "Nothing in the way, found"], first.Lights.Select(light => light.Said));
        Assert.Equal("mark-hall-three-lit", Shown<TintedMask>(window, "HallMark").Mark);
        Assert.True(Find<Button>(window, "LaunchButton").IsEffectivelyEnabled);
        Assert.Single(Accents(window));
        Assert.Empty(KeyboardRing.CutOff(window, "HallButton"));
        Screenshots.Save(window, "p2.11-13-hall");

        await PressAsync(window, "HallButton", () => viewModel.Home.Guide.IsShown);

        Assert.Equal(FirstRunStage.None, first.Stage);
        Assert.True(viewModel.Home.ShowsGuide);
        Assert.Equal(GuideStepKind.AddMods, viewModel.Home.Guide.Current!.Kind);
    }

    [AvaloniaFact]
    public async Task StartTheGuide_OpensIt_ForAPlayerWhoSkippedItBefore()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await viewModel.Home.Guide.SkipCommand.ExecuteAsync(null);
        Assert.False(viewModel.Home.Guide.IsShown);

        await FindYourGameAsync(window, viewModel);
        await PressAsync(window, "HallButton", () => viewModel.Home.Guide.IsShown);

        Assert.True(viewModel.Home.ShowsGuide);
        Assert.Equal(GuideStepKind.AddMods, viewModel.Home.Guide.Current!.Kind);
    }

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task WithMotionOff_OrInKorcari_TheHallIsLitAtOnce(bool animations, bool korcari)
    {
        _host.Animations.AreOn = animations;
        var (window, viewModel) = await _scenario.OpenAsync();
        if (korcari)
        {
            Switcher.Apply(AppThemes.Korcari);
        }

        await FindYourGameAsync(window, viewModel);

        Assert.Equal(3, viewModel.Home.First.Lit);
        Assert.Empty(_scenario.Waits);
        Assert.Null(Shown<TintedMask>(window, "HallMark").Player.Strip); // A still.
        Screenshots.Save(window, korcari ? "p2.11-13-hall-korcari" : "p2.11-13-hall-still");
    }

    [AvaloniaFact]
    public async Task ACheckThatFindsAFault_SaysNotReadyYet_AndItsButtonOpensTroubleshooting()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await FindYourGameAsync(window, viewModel);
        var first = viewModel.Home.First;

        await first.ShowReportAsync([new(DiagnosticSeverity.Error, DiagnosticCodes.DocumentsDirectoryNotFound, "Gone.")]);
        Settle(window);

        Assert.Equal(1, first.Lit); // Put out at once, not in turn.
        Assert.Equal(("Not ready yet", "See what's wrong"), (first.HallTitle, first.HallButton));
        Assert.Equal(["Your game, found", "Your saves and mods", "Nothing in the way"], first.Lights.Select(light => light.Said));
        Screenshots.Save(window, "p2.11-13-hall-not-ready");

        await PressAsync(window, "HallButton", () => viewModel.SelectedPage == MainWindowViewModel.SettingsPage);
        Assert.Equal(SettingsPart.Troubleshooting, viewModel.Settings.Part);
        Assert.Equal(FirstRunStage.Hall, first.Stage); // It waits for a check that finds everything.

        await first.ShowReportAsync(issues: null); // A check that couldn't run lights nothing, and isn't "no game".
        Assert.Equal((FirstRunStage.Hall, 0), (first.Stage, first.Lit));
    }

    [AvaloniaFact]
    public async Task NoGameFound_ShowsTheCompass_PlayWaits_AndLookAgainFindsItOnceItsThere()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel) = await _scenario.OpenAsync(withGame: false);
        await FindYourGameAsync(window, viewModel);
        var first = viewModel.Home.First;

        Assert.Equal(FirstRunStage.NoGame, first.Stage);
        Assert.True(Shown<TintedMask>(window, "Compass").IsEffectivelyVisible);
        Assert.False(Find<Button>(window, "LaunchButton").IsEffectivelyEnabled);
        Assert.Single(Accents(window));
        Assert.Empty(Small(window));
        Screenshots.Save(window, "p2.11-13-no-game");

        await PressAsync(window, "LookAgainButton", () => first.StatusMessage.Length > 0);
        Assert.StartsWith("Still no game found.", first.StatusMessage, StringComparison.Ordinal);
        Assert.True(Shown<TextBlock>(window, "LookedAgain").IsEffectivelyVisible);

        _scenario.SeedGame();
        await PressAsync(window, "LookAgainButton", () => first.Lit == 3);
        Assert.Equal(FirstRunStage.Hall, first.Stage);
        Assert.True(Find<Button>(window, "LaunchButton").IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public async Task NoGameFound_InKorcari_IsWordsAlone_AndChooseTheFolderOpensGameFolders()
    {
        var (window, viewModel) = await _scenario.OpenAsync(withGame: false);
        Switcher.Apply(AppThemes.Korcari);
        await FindYourGameAsync(window, viewModel);

        Assert.False(Find<TintedMask>(window, "Compass").IsVisible); // A place picture has no plain copy (§5).
        Screenshots.Save(window, "p2.11-13-no-game-korcari");

        await PressAsync(window, "ChooseFolderButton", () => viewModel.SelectedPage == MainWindowViewModel.SettingsPage);
        Assert.Equal(SettingsPart.GameFolders, viewModel.Settings.Part);
    }

    [AvaloniaFact]
    public async Task AtTheSmallestWindow_EveryCardsButtonsAreReachable()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        (window.Width, window.Height) = (720, 480);
        Settle(window);

        Assert.Empty(KeyboardRing.CutOff(window, "FindYourGameButton"));
        Screenshots.Save(window, "p2.11-13-welcome-smallest");

        await FindYourGameAsync(window, viewModel);

        // Once the newly lit Hall is laid out: measured before, the ring's frames are taken a scroll apart.
        var button = Shown<Button>(window, "HallButton");
        button.FindAncestorOfType<ScrollViewer>()!.ScrollToEnd(); // Home scrolls: the card is taller than 480.
        Settle(window);
        Assert.Empty(KeyboardRing.CutOff(window, button));
        Screenshots.Save(window, "p2.11-13-hall-smallest");
    }
}
