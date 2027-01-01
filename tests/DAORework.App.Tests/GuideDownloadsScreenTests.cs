using System.IO.Abstractions.TestingHelpers;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Common;
using DAORework.Core.Mods;
using Xunit;
using static DAORework.App.Tests.FirstRunScenario;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>
/// <i>Add mods</i> with new downloads (ADR-0072 §4, M8): each is a card, pressed or dragged onto the bookcase to add it,
/// looked at first as a dropped file is, and the guide goes on once one is in.
/// </summary>
public sealed class GuideDownloadsScreenTests : IDisposable
{
    private static readonly string _downloads = AddModsSheetTests.Downloads;
    private readonly AppTestHost _host = new();
    private readonly FirstRunScenario _first;
    private readonly ModsTabScenario _mods;

    public GuideDownloadsScreenTests()
    {
        _first = new FirstRunScenario(_host);
        _mods = new ModsTabScenario(_host);
        _host.KnownFolders.Downloads = _downloads;
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task NewDownloads_AreCards_AndPressingOneAddsIt_AndTheGuideGoesOn()
    {
        var (window, viewModel) = await StartTheGuideAsync("Blue Hair", "Warm Cloaks");
        var guide = viewModel.Home.Guide;

        Assert.Equal(GuideStepKind.AddMods, guide.Current!.Kind);
        Assert.Equal(["Blue Hair", "Warm Cloaks"], guide.Downloads.Cards.Select(card => card.Title).Order()); // New downloads' order.
        Assert.Equal(guide.Downloads.Cards.Select(card => $"Add {card.Title}"), Cards(window).Select(Avalonia.Automation.AutomationProperties.GetName));
        var pressed = guide.Downloads.Cards[0].Title;
        Assert.True(Shown<TextBlock>(window, "DownloadsText").IsEffectivelyVisible);
        Assert.False(Find<Button>(window, "GuideButton").IsVisible); // The cards are the step's buttons now.
        Assert.False(Find<Button>(window, "AllDownloadsButton").IsVisible);
        Assert.Equal("DownloadCard", Focused(window)); // Its button went, and the first card stands in for it.
        Screenshots.Save(window, "p2.11-13-guide-add-mods-cards");

        await PressAsync(window, Cards(window)[0], () => viewModel.Library.Mods.Count == 1 && guide.Current!.Kind == GuideStepKind.TurnThemOn && guide.Downloads.Cards.Count == 1); // Its card goes last.

        Assert.Equal(pressed, Assert.Single(viewModel.Library.Mods).Title);
        Assert.DoesNotContain(viewModel.ModsTab.NewDownloads.Rows, row => row.Title == pressed); // Not offered again.
        Assert.Equal("GuideButton", Focused(window)); // On with the guide, where the keyboard is.
    }

    [AvaloniaFact]
    public async Task TheLastCard_AddedFromAStepGoneBackTo_LeavesTheKeyboardOnTheStepsButton()
    {
        var (window, viewModel) = await StartTheGuideAsync("Blue Hair", "Warm Cloaks");
        var guide = viewModel.Home.Guide;
        await PressAsync(window, Cards(window)[0], () => guide.Current!.Kind == GuideStepKind.TurnThemOn && guide.Downloads.Cards.Count == 1);
        await PressAsync(window, Shown<ItemsControl>(window, "GuideLanterns").GetVisualDescendants().OfType<Button>().ElementAt(1), () => guide.ShowsAdd);

        await PressAsync(window, Assert.Single(Cards(window)), () => viewModel.Library.Mods.Count == 2 && !guide.Downloads.Any);

        Assert.Equal(GuideStepKind.AddMods, guide.Current!.Kind); // Done before, so it stays.
        Assert.Equal("GuideButton", Focused(window)); // The card went, and its step's button is back.
    }

    [AvaloniaFact]
    public async Task ADownloadThatArrives_WhileAddModsShows_BecomesACard()
    {
        var (window, viewModel) = await StartTheGuideAsync();
        Assert.True(Shown<Button>(window, "GuideButton").IsEffectivelyVisible); // None yet: the step's button opens the sheet.

        SaveDownload("Warm Cloaks");
        await viewModel.ModsTab.NewDownloads.LookAsync(TestContext.Current.CancellationToken); // As the window coming back does.
        Settle(window);

        Assert.Equal("Add Warm Cloaks", Avalonia.Automation.AutomationProperties.GetName(Assert.Single(Cards(window))));
        Assert.False(Find<Button>(window, "GuideButton").IsVisible);
    }

    [AvaloniaFact]
    public async Task ACard_LetGoOverTheBookcase_IsAdded()
    {
        var (window, viewModel) = await StartTheGuideAsync("Blue Hair");
        window.CaptureRenderedFrame(); // A press finds what was drawn last.
        var card = Assert.Single(Cards(window));
        var start = card.TranslatePoint(new Point(10, 10), window)!.Value;
        var picture = Shown<Panel>(window, "GuidePicture");
        var end = picture.TranslatePoint(new Point(picture.Bounds.Width / 2, picture.Bounds.Height / 2), window)!.Value;
        var text = Shown<TextBlock>(window, "DownloadsText");
        var elsewhere = text.TranslatePoint(new Point(4, 4), window)!.Value;

        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(elsewhere);
        window.MouseUp(elsewhere, MouseButton.Left);
        await UntilAsync(() => !viewModel.Home.Guide.Downloads.AddCommand.IsRunning); // Were it added, once that's done.
        Assert.Empty(viewModel.Library.Mods); // Let go away from the bookcase, it stays a card.

        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(end);
        window.MouseUp(end, MouseButton.Left);
        await UntilAsync(() => viewModel.Library.Mods.Count == 1);

        Assert.Equal("Blue Hair", Assert.Single(viewModel.Library.Mods).Title);
    }

    [AvaloniaFact]
    public async Task MoreDownloadsThanCards_TheRestAreOnAddMods()
    {
        var (window, viewModel) = await StartTheGuideAsync("Alpha", "Bravo", "Charlie", "Delta", "Echo");

        Assert.Equal(4, Cards(window).Count);
        var all = Shown<Button>(window, "AllDownloadsButton");
        Assert.Equal("All 5 downloads", all.Content);

        await PressAsync(window, all, () => viewModel.ModsTab.AddMods.IsOpen);
        await UntilAsync(() => viewModel.ModsTab.AddMods.Rows.Count == 5); // The sheet offers every one.
    }

    [AvaloniaFact]
    public async Task ACardLikeAModInTheGame_IsLookedAtFirst_AndNothingIsAdded()
    {
        var (window, viewModel) = await StartTheGuideAsync("Hair Pack");
        var guide = viewModel.Home.Guide;
        _host.FileSystem.AddFile(Path.Combine(GamePaths.OverrideDirectory(_mods.DocumentsDirectory), "Old Hair", "hair_pack.erf"), new MockFileData("x"));
        await viewModel.HandInstalled.ScanCommand.ExecuteAsync(null);
        guide.GoToCommand.Execute(guide.Lanterns[1]); // Done now, as the game has mods, but still there to go back to.
        Settle(window);

        await PressAsync(window, Assert.Single(Cards(window)), () => viewModel.ModsTab.LookFirst.IsShown);

        Assert.Empty(viewModel.Library.Mods);
        Assert.Equal("Hair Pack looks like Old Hair, which is already in your game.", Assert.Single(viewModel.ModsTab.LookFirst.Held).Line);
        Assert.Single(guide.Downloads.Cards); // Offered until the player answers (#189).
    }

    private static List<Button> Cards(Window window) =>
        [.. Shown<ItemsControl>(window, "GuideDownloads").GetVisualDescendants().OfType<Button>().Where(button => button.Name == "DownloadCard")];

    // A mod in the downloads folder: an .erf, as a mod has, and a .dds alone isn't counted as one.
    private void SaveDownload(string name) =>
        _mods.SaveZip(Path.Combine(_downloads, $"{name}.zip"), ($"{name.Replace(' ', '_').ToLowerInvariant()}.erf", "x"));

    // The guide with these new in the downloads folder, which DAORework is looking in.
    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> StartTheGuideAsync(params string[] names)
    {
        var (window, viewModel) = await _first.OpenAsync();
        var downloads = viewModel.ModsTab.NewDownloads;
        await downloads.Settings.TurnOnCommand.ExecuteAsync(null);
        foreach (var name in names)
        {
            SaveDownload(name);
        }

        await downloads.LookAsync(TestContext.Current.CancellationToken);
        await FindYourGameAsync(window, viewModel);
        await PressAsync(window, "HallButton", () => viewModel.Home.Guide.IsShown);
        return (window, viewModel);
    }
}
