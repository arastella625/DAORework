using System.IO.Abstractions.TestingHelpers;
using Avalonia;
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
        Assert.Equal(GuideStepKind.AddMods, guide.Current!.Kind);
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
        Assert.Equal(GuideStepKind.TurnThemOn, guide.Current!.Kind); // Done, so it goes on by itself.
        Assert.Equal("GuideButton", Focused(window)); // The keyboard stays on the step's button.
        Assert.Equal(56, Assert.Single(Shown<ItemsControl>(window, "Crests").GetVisualDescendants().OfType<TintedMask>()).Bounds.Width); // Hung, larger.
        var turnOn = Named(window, "Turn on Hair Pack");
        Assert.Empty(KeyboardRing.CutOff(window, turnOn));
        Screenshots.Save(window, "p2.11-13-guide-turn-them-on");
        await PressAsync(window, turnOn, () => viewModel.ModsTab.Activation.Preview.Title == "Turn on Hair Pack"); // Its preview, as on Mods.
        await viewModel.ModsTab.Activation.ApplyCommand.ExecuteAsync(null);
        Settle(window);

        crest = Assert.Single(guide.Shelf.Crests);
        Assert.True(crest.IsOn);
        Assert.True(crest.Lifts); // The one just turned on lifts, once.
        Assert.True(guide.Lanterns[2].IsDone);
        await UntilAsync(() => guide.Current!.Kind == GuideStepKind.Play); // On by itself again.
        Assert.Equal("GuideButton", Focused(window)); // Its step's button, now Play.
        guide.GoToCommand.Execute(guide.Lanterns[2]);
        Settle(window);
        Assert.True(Named(window, "Turn off Hair Pack").IsEffectivelyVisible); // Gone back to, it shows the switch on.
        guide.GoToCommand.Execute(guide.Lanterns[3]);
        Settle(window);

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
        viewModel.Home.Guide.GoToCommand.Execute(viewModel.Home.Guide.Lanterns[1]);
        Settle(window);
        Assert.Equal(!korcari, Find<ShelvedBooks>(window, "GuideBooks").IsEffectivelyVisible);
        Assert.Equal(korcari, Find<ItemsControl>(window, "Crests").IsEffectivelyVisible); // No bookcase, so the crests.
        Screenshots.Save(window, korcari ? "p2.11-13-guide-korcari" : "p2.11-13-guide-still");
    }

    [AvaloniaFact]
    public async Task TheBookcase_HoldsWhatFitsTheSmallestWindow_AndSeeThemAllOpensMods()
    {
        var (window, viewModel) = await StartTheGuideAsync();
        (window.Width, window.Height) = (720, 480);
        var guide = viewModel.Home.Guide;
        foreach (var name in new[] { "Alpha", "Bravo", "Charlie", "Delta", "Echo", "Foxtrot" })
        {
            await _mods.ImportAsync(viewModel, MockUnixSupport.Path($@"C:\Users\Me\Downloads\{name}.zip"), ($"{name}.dds", name));
        }

        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        Settle(window);
        Assert.Equal(6, guide.Shelf.Crests.Count); // Two shelves of three.
        Assert.False(Find<Button>(window, "SeeThemAllButton").IsVisible); // All six are on it.
        Assert.Equal([3, 3], Rows(window)); // Hung, three to a row…
        Assert.All(
            Shown<ItemsControl>(window, "GuideSwitches").GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible),
            button => Assert.Empty(KeyboardRing.CutOff(window, button)));
        Screenshots.Save(window, "p2.11-13-guide-six-smallest");
        guide.GoToCommand.Execute(guide.Lanterns[1]);
        Settle(window);
        Assert.False(Find<ItemsControl>(window, "Crests").IsEffectivelyVisible); // …and on the bookcase, books.
        Assert.Equal(viewModel.ModsTab.Library.Mods.Select(mod => mod.Id), Shown<ShelvedBooks>(window, "GuideBooks").Ids);
        Screenshots.Save(window, "guide-books-smallest");
        guide.GoToCommand.Execute(guide.Lanterns[2]);

        await _mods.ImportAsync(viewModel, MockUnixSupport.Path(@"C:\Users\Me\Downloads\Golf.zip"), ("Golf.dds", "Golf"));
        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        Settle(window);

        Assert.Equal(viewModel.ModsTab.Library.Mods.Take(GuideShelfViewModel.Holds).Select(mod => mod.Title), guide.Shelf.Crests.Select(crest => crest.Title));
        await PressAsync(window, "SeeThemAllButton", () => viewModel.SelectedPage == MainWindowViewModel.ModsPage); // The rest are on Mods.
    }

    [AvaloniaFact]
    public async Task AFileTheBookcaseCantAdd_SaysSoUnderIt()
    {
        var (window, viewModel) = await StartTheGuideAsync();
        var shelf = viewModel.Home.Guide.Shelf;
        var broken = MockUnixSupport.Path(@"C:\Users\Me\Downloads\Broken.zip");
        _host.FileSystem.AddFile(broken, new MockFileData("not a zip"));

        await shelf.DropAsync([broken], TestContext.Current.CancellationToken);
        Settle(window);

        Assert.Equal("That file couldn't be added. Mods says why.", shelf.Said);
        Assert.True(Shown<TextBlock>(window, "ShelfSaid").IsEffectivelyVisible);
        Assert.Empty(shelf.Crests);
    }

    [AvaloniaFact]
    public async Task ModsAlreadyInTheGame_TurnThemOnTakesThemOver()
    {
        _host.SeedRealisticInstall(); // Its override folder holds mods put there by hand.
        var (window, viewModel) = await _first.OpenAsync(withGame: false);
        await FindYourGameAsync(window, viewModel);
        await UntilAsync(() => viewModel.ModsTab.NextMove.Facts?.FoundInGame > 0); // Found by the time the Hall is lit.
        await PressAsync(window, "HallButton", () => viewModel.Home.Guide.IsShown);
        var guide = viewModel.Home.Guide;

        Assert.Equal(GuideStepKind.TurnThemOn, guide.Current!.Kind); // Added: they're in the game.
        Assert.True(guide.TakesOver);
        Assert.Equal("Take them over", Shown<Button>(window, "GuideButton").Content);
        Assert.False(Find<TextBlock>(window, "ShelfEmpty").IsEffectivelyVisible); // Not "your bookcase is empty".

        await PressAsync(window, "GuideButton", () => viewModel.SelectedPage == MainWindowViewModel.ModsPage);
    }

    private static Button Named(Window window, string name) =>
        window.GetVisualDescendants().OfType<Button>().Single(button => button.IsEffectivelyVisible && AutomationProperties.GetName(button) == name);

    // The real way in: Welcome's Find your game, then the Hall's Start the guide.
    // How many crests each row of the picture holds, top to bottom.
    private static List<int> Rows(Window window)
    {
        var crests = Shown<ItemsControl>(window, "Crests");
        return [.. crests.GetVisualDescendants().OfType<TintedMask>().GroupBy(crest => crest.TranslatePoint(default, crests)!.Value.Y).Select(row => row.Count())];
    }

    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> StartTheGuideAsync()
    {
        var (window, viewModel) = await _first.OpenAsync();
        await FindYourGameAsync(window, viewModel);
        await PressAsync(window, "HallButton", () => viewModel.Home.Guide.IsShown);
        return (window, viewModel);
    }
}
