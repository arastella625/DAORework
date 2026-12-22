using Avalonia.Headless.XUnit;
using DAORework.App.ViewModels;
using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Mods;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>The cozy guide on Home (P2.9-03, ADR-0051, ADR-0072 §4): where it starts, where its buttons go, its lanterns, and closing it for good.</summary>
public sealed class CozyGuideScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public CozyGuideScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task APlayerWithAProfile_StartsAtAddMods_ItsFirstLanternLit_AndItsButtonOpensTheSheet()
    {
        _host.SeedRealisticInstall();
        _host.FileSystem.Directory.Delete(GamePaths.OverrideDirectory(_scenario.DocumentsDirectory), recursive: true); // Nothing to take over.
        var (_, viewModel) = await _scenario.OpenAsync(seedInstall: false);
        var guide = viewModel.Home.Guide;

        Assert.True(guide.IsShown);
        Assert.True(viewModel.Home.ShowsGuide); // A profile from before has no Hall (ADR-0072 §2).
        Assert.False(viewModel.Home.ShowsFirst);
        Assert.Equal(GuideStepKind.AddMods, guide.Current!.Kind);
        Assert.Equal("Step 2 of 4", guide.StepOf);
        Assert.Equal([true, false, false, false], guide.Lanterns.Select(lantern => lantern.IsDone));
        Assert.Equal("Not now", guide.NextLabel); // Its own button is the main one until it's done.

        await guide.TakeStepCommand.ExecuteAsync(null);

        Assert.True(viewModel.ModsTab.AddMods.IsOpen); // On Home, over the guide (ADR-0072 §4).
        Assert.Equal(MainWindowViewModel.ModsPage, viewModel.SelectedPage); // Where the scenario left it: nothing moved.
    }

    [AvaloniaFact]
    public async Task AStepDoneElsewhere_LightsItsLantern_AndTheGuideGoesOn_ThenPlayFinishesIt()
    {
        _host.SeedRealisticInstall();
        _host.FileSystem.Directory.Delete(GamePaths.OverrideDirectory(_scenario.DocumentsDirectory), recursive: true); // Nothing to take over.
        var (window, viewModel) = await _scenario.OpenAsync(seedInstall: false);
        var guide = viewModel.Home.Guide;
        await _scenario.ImportHairPackAsync(viewModel);

        Assert.Equal(GuideStepKind.TurnThemOn, guide.Current!.Kind); // Add mods is done, on Mods, so it went on by itself.
        Assert.True(guide.Lanterns[1].IsDone && guide.Lanterns[1].JustLit);
        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        window.UpdateLayout();
        Screenshots.Save(window, "cozy-guide");

        guide.GoToCommand.Execute(guide.Lanterns[1]);
        Assert.Equal(("Next", GuideStepKind.AddMods), (guide.NextLabel, guide.Current!.Kind)); // A step done stays when gone back to…
        guide.Follow(viewModel.ModsTab.NextMove.Facts!);
        Assert.Equal(GuideStepKind.AddMods, guide.Current!.Kind); // …however often the window looks again.
        guide.NextCommand.Execute(null);
        await guide.TakeStepCommand.ExecuteAsync(null);
        Assert.Equal(MainWindowViewModel.ModsPage, viewModel.SelectedPage);
        await _scenario.ActivateHairPackAsync(viewModel);
        Assert.True(guide.IsShown); // On to Play, though a mod is on now.
        Assert.Equal(GuideStepKind.Play, guide.Current!.Kind);
        Assert.True(guide.Lanterns[2].JustLit && !guide.Lanterns[1].JustLit); // One flame at a time.

        await guide.TakeStepCommand.ExecuteAsync(null);

        Assert.False(guide.IsShown); // The game started, so the guide is finished.
        Assert.True(guide.JustFinished);
        Assert.True((await _host.Resolve<IPreferencesStore>().LoadAsync(TestContext.Current.CancellationToken)).Value.GuideClosed);
    }

    [AvaloniaFact]
    public async Task APlayerWithModsOnAlready_NeverSeesIt()
    {
        var (_, viewModel) = await _scenario.OpenAsync(seedInstall: false);
        await _scenario.ImportHairPackAsync(viewModel);
        await _scenario.ActivateHairPackAsync(viewModel);

        var reopened = _host.Resolve<MainWindowViewModel>();
        await reopened.InitializeAsync(TestContext.Current.CancellationToken);
        await reopened.SelectProfileAsync("Default", TestContext.Current.CancellationToken);

        Assert.False(reopened.Home.Guide.IsShown);
    }

    [AvaloniaFact]
    public async Task Skipping_ClosesItForGood_AndSettingsBringsItBackAtTheFirstStepNotDone()
    {
        var (_, viewModel) = await _scenario.OpenAsync(seedInstall: false);
        var guide = viewModel.Home.Guide;

        await guide.SkipCommand.ExecuteAsync(null);

        Assert.False(guide.IsShown);
        Assert.False(guide.JustFinished); // Skipping isn't finishing, so You're set isn't said.
        var reopened = _host.Resolve<MainWindowViewModel>(); // The window opened again, with where the player is known.
        await reopened.InitializeAsync(TestContext.Current.CancellationToken);
        await reopened.SelectProfileAsync("Default", TestContext.Current.CancellationToken);
        Assert.False(reopened.Home.Guide.IsShown);
        Assert.False(reopened.Home.ShowsGuide);

        await guide.ShowAgainCommand.ExecuteAsync(null);

        Assert.True(guide.IsShown);
        Assert.Equal(GuideStepKind.AddMods, guide.Current!.Kind);
    }
}
