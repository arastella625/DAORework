using System.IO.Abstractions.TestingHelpers;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Tests.Themes;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Mods;
using Xunit;
using static DAORework.App.Tests.FirstRunScenario;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>
/// The guide's card after the Hall (P2.11-13, ADR-0072 §4, §5): each step's picture is the thing itself, its lanterns
/// go to their steps, and everything is a button the keyboard reaches.
/// </summary>
public sealed class GuideCardScreenTests : IDisposable
{
    private static readonly string _download = MockUnixSupport.Path(@"C:\Users\Me\Downloads\Hair Pack.zip");
    private readonly AppTestHost _host = new();
    private readonly FirstRunScenario _first;
    private readonly ModsTabScenario _mods;

    public GuideCardScreenTests()
    {
        _first = new FirstRunScenario(_host);
        _mods = new ModsTabScenario(_host);
    }

    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.

    public void Dispose()
    {
        Switcher.Apply(AppThemes.Default);
        _host.Dispose();
    }

    [AvaloniaFact]
    public async Task ADownloadOnTheBookcase_ShowsItsCrest_ItsSwitchLiftsIt_AndTheDoorsPlay()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel) = await StartTheGuideAsync();
        var guide = viewModel.Home.Guide;
        Assert.True(Shown<TintedMask>(window, "GuideBookcase").IsEffectivelyVisible);
        Assert.Empty(guide.Shelf.Crests);
        Assert.Single(Accents(window));
        Screenshots.Save(window, "p2.11-13-guide-add-mods");

        _mods.SaveZip(_download, ("hair_pack.dds", "DDS hair"));
        await guide.Shelf.DropAsync([_download], TestContext.Current.CancellationToken); // What the bookcase's drop does.
        Settle(window);

        var crest = Assert.Single(guide.Shelf.Crests);
        Assert.Equal("Hair Pack", crest.Title);
        Assert.True(guide.Lanterns[1].IsDone);
        Assert.Single(Shown<ItemsControl>(window, "ShelfCrests").GetVisualDescendants().OfType<TintedMask>());

        await PressAsync(window, "GuideNextButton", () => guide.Current!.Kind == GuideStepKind.TurnThemOn);
        Assert.True(Shown<ItemsControl>(window, "HungCrests").IsEffectivelyVisible);
        var turnOn = Named(window, "Turn on Hair Pack");
        Assert.Empty(KeyboardRing.CutOff(window, turnOn));
        await PressAsync(window, turnOn, () => viewModel.ModsTab.Activation.Preview.Title == "Turn on Hair Pack"); // Its preview, as on Mods.
        await viewModel.ModsTab.Activation.ApplyCommand.ExecuteAsync(null);
        Settle(window);

        crest = Assert.Single(guide.Shelf.Crests);
        Assert.True(crest.IsOn);
        Assert.True(crest.Lifts); // The one just turned on lifts, once.
        Assert.True(guide.Lanterns[2].IsDone);
        Assert.True(Named(window, "Turn off Hair Pack").IsEffectivelyVisible);
        Screenshots.Save(window, "p2.11-13-guide-turn-them-on");

        await PressAsync(window, "GuideNextButton", () => guide.Current!.Kind == GuideStepKind.Play);
        var doors = Shown<Button>(window, "GuideDoors");
        Assert.Equal("Play", AutomationProperties.GetName(doors));
        Assert.Equal(FirstRunMarks.Doors, doors.GetVisualDescendants().OfType<TintedMask>().Single().Mark);
        Assert.Empty(Small(window));
        Screenshots.Save(window, "p2.11-13-guide-play");

        await PressAsync(window, doors, () => !guide.IsShown);
        Assert.True(guide.JustFinished); // Play finishes it (ADR-0051 §3).
    }

    [AvaloniaFact]
    public async Task EachLantern_HasAName_AndGoesToItsStep_FromTheKeyboard()
    {
        var (window, viewModel) = await StartTheGuideAsync();
        var guide = viewModel.Home.Guide;
        var lanterns = Shown<ItemsControl>(window, "GuideLanterns").GetVisualDescendants().OfType<Button>().Where(button => button.Name == "GuideLantern").ToList();

        Assert.Equal(["Find your game, done", "Add mods", "Turn them on", "Play"], lanterns.Select(AutomationProperties.GetName));
        Assert.All(lanterns, lantern => Assert.True(lantern.Bounds.Width >= 24 && lantern.Bounds.Height >= 24));
        Assert.Empty(KeyboardRing.CutOff(window, lanterns[3]));

        await PressAsync(window, lanterns[3], () => guide.Current!.Kind == GuideStepKind.Play);
        Assert.Contains("current", lanterns[3].Classes);
        Assert.Equal("Step 4 of 4", guide.StepOf);

        await PressAsync(window, lanterns[1], () => guide.Current!.Kind == GuideStepKind.AddMods);
        Assert.DoesNotContain("current", lanterns[3].Classes);
    }

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task WithMotionOff_OrInKorcari_TheGuideIsStills(bool animations, bool korcari)
    {
        _host.Animations.AreOn = animations;
        var (window, viewModel) = await StartTheGuideAsync();
        if (korcari)
        {
            Switcher.Apply(AppThemes.Korcari);
        }

        await _mods.ImportHairPackAsync(viewModel); // The Add mods lantern lights.
        Settle(window);

        var masks = ShownCard(window).GetVisualDescendants().OfType<TintedMask>().Where(mask => mask.IsEffectivelyVisible);
        Assert.All(masks, mask => Assert.Null(mask.Player.Strip));
        Assert.Equal(korcari, Find<TintedMask>(window, "GuideBookcase").Source is null); // A place picture has no plain copy (§5).
        Screenshots.Save(window, korcari ? "p2.11-13-guide-korcari" : "p2.11-13-guide-still");
    }

    [AvaloniaFact]
    public async Task TheBookcase_HoldsTheFirstThreeMods_AndTheRestAreOnMods()
    {
        var (_, viewModel) = await StartTheGuideAsync();
        foreach (var name in new[] { "Alpha", "Bravo", "Charlie", "Delta" })
        {
            await _mods.ImportAsync(viewModel, MockUnixSupport.Path($@"C:\Users\Me\Downloads\{name}.zip"), ($"{name}.dds", name));
        }

        Assert.Equal(4, viewModel.ModsTab.Library.Mods.Count);
        Assert.Equal(viewModel.ModsTab.Library.Mods.Take(GuideShelfViewModel.Holds).Select(mod => mod.Title), viewModel.Home.Guide.Shelf.Crests.Select(crest => crest.Title));
    }

    private static Button Named(Window window, string name) =>
        window.GetVisualDescendants().OfType<Button>().Single(button => button.IsEffectivelyVisible && AutomationProperties.GetName(button) == name);

    // The real way in: Welcome's Find your game, then the Hall's Start the guide.
    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> StartTheGuideAsync()
    {
        var (window, viewModel) = await _first.OpenAsync();
        await FindYourGameAsync(window, viewModel);
        await PressAsync(window, "HallButton", () => viewModel.Home.Guide.IsShown);
        Assert.Equal(GuideStepKind.AddMods, viewModel.Home.Guide.Current!.Kind);
        return (window, viewModel);
    }
}
