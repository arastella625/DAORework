using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods;
using Xunit;
using static DAORework.App.Tests.FirstRunScenario;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>
/// The first run again (ADR-0072 §2, §6): after a restart, from the header's <i>New profile…</i>, and where the keyboard
/// and a screen reader land as its cards change.
/// </summary>
public sealed class FirstRunAgainTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly FirstRunScenario _scenario;

    public FirstRunAgainTests()
    {
        _scenario = new FirstRunScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task NoGameFound_IsThereAgainAfterARestart_AndPlayStillWaits()
    {
        var (window, viewModel) = await _scenario.OpenAsync(withGame: false);
        await FindYourGameAsync(window, viewModel);
        Assert.Equal(FirstRunStage.NoGame, viewModel.Home.First.Stage);
        window.Close();

        var (again, reopened) = await _scenario.OpenAsync(withGame: false);
        await UntilAsync(() => reopened.Home.First.NoGame); // Once the profile's check is in.
        Settle(again);

        Assert.True(Shown<Button>(again, "LookAgainButton").IsEffectivelyVisible);
        Assert.False(Find<Button>(again, "LaunchButton").IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public async Task TheHall_IsThereAgainAfterARestart_UntilStartTheGuide()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await FindYourGameAsync(window, viewModel);
        window.Close();

        var (again, reopened) = await _scenario.OpenAsync(withGame: false); // The game is where it was.
        await UntilAsync(() => reopened.Home.First.HallButton is not null);
        Assert.Equal(("All set", "Start the guide"), (reopened.Home.First.HallTitle, reopened.Home.First.HallButton));
        await PressAsync(again, "HallButton", () => reopened.Home.Guide.IsShown);
        again.Close();

        var (_, last) = await _scenario.OpenAsync(withGame: false);
        await UntilAsync(() => last.Home.ShowsGuide);
        Assert.Equal(FirstRunStage.None, last.Home.First.Stage); // Started: the Hall is done with.
    }

    [AvaloniaFact]
    public async Task AFirstProfileFromTheHeader_OpensTheHallToo()
    {
        var (window, viewModel) = await _scenario.OpenAsync(withGame: false);

        await PressAsync(window, "FirstProfileButton", () => viewModel.Profiles.IsNaming);
        viewModel.Profiles.NewProfileName = "Mine";
        await viewModel.Profiles.CreateProfileCommand.ExecuteAsync(null);
        await UntilAsync(() => viewModel.Home.First.NoGame);
        Settle(window);

        Assert.False(Find<Button>(window, "LaunchButton").IsEffectivelyEnabled); // No game, so Play waits (§6).
    }

    [AvaloniaFact]
    public async Task TheKeyboard_LandsOnEachNewCardsButton()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var guide = viewModel.Home.Guide;

        await FindYourGameAsync(window, viewModel); // Its sheet closes as Welcome goes.
        Assert.Equal("HallButton", Focused(window));

        await PressAsync(window, "HallButton", () => guide.IsShown);
        Assert.Equal("GuideButton", Focused(window));

        await PressAsync(window, "GuideNextButton", () => guide.Current!.Kind == GuideStepKind.TurnThemOn);
        await PressAsync(window, "GuideNextButton", () => guide.Current!.Kind == GuideStepKind.Play);
        Assert.Equal("GuideButton", Focused(window)); // Next has gone on the last step.
    }

    [AvaloniaFact]
    public async Task EachOfTheHallsChecks_SaysWhetherItsFound_ToAScreenReader()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await FindYourGameAsync(window, viewModel);

        Assert.Equal(["Your game, found", "Your saves and mods, found", "Nothing in the way, found"], Read(window));

        await viewModel.Home.First.ShowReportAsync([new(DiagnosticSeverity.Error, DiagnosticCodes.DocumentsDirectoryNotFound, "Gone.")]);
        Settle(window);

        Assert.Equal(["Your game, found", "Your saves and mods", "Nothing in the way"], Read(window));
    }

    // What Narrator reads of each check: what's on screen, in the order of the tree, that a reader is told of.
    private static IEnumerable<string> Read(MainWindow window) =>
        window.GetVisualDescendants().OfType<Grid>().Where(check => check.Name == "HallCheck" && check.IsEffectivelyVisible).Select(check => string.Join(
            ", ",
            check.Children.Where(part => part.IsVisible).Select(ControlAutomationPeer.CreatePeerForElement).Where(peer => peer.IsControlElement()).Select(peer => peer.GetName())));

    private static string? Focused(MainWindow window)
    {
        Settle(window);
        return (window.FocusManager?.GetFocusedElement() as Control)?.Name;
    }
}
