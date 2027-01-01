using System.IO.Abstractions.TestingHelpers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Mods.Library;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>
/// The crest of a mod with no picture (ADR-0050 §3, P2.10-08): our own banner with its kind's sign, in the list, on a
/// card and on the mod's page, each the drawing made for that size.
/// </summary>
public sealed class ModCrestScreenTests : IDisposable
{
    private const string Hammer = "mark-banner-override-hammer";
    private const string Key = "mark-banner-add-in-key";

    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public ModCrestScreenTests()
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
    public void EveryKindOfMod_HasItsOwnCrest()
    {
        Assert.Equal(Enum.GetValues<ModKind>().Order(), ModCrests.All.Keys.Order());
        Assert.Equal(Hammer, ModCrests.All[ModKind.Override]);
        Assert.Equal(Key, ModCrests.All[ModKind.AddIn]);
        Assert.Equal("mark-banner-runs-in-the-game-wheel", ModCrests.All[ModKind.GameProgram]);
    }

    [AvaloniaFact]
    public void EveryCrest_IsFoundAndTinted_InEveryLook() =>
        MarkSheet.SaveInEveryLook("p2.10-08-crests", new[] { ModCrests.RowSize, ModCrests.PageSize }.SelectMany(size => ModCrests.All.Values.Select(mark => (mark, size, ModCrests.Tint))));

    [AvaloniaFact]
    public async Task AModWithNoPicture_ShowsItsKindsCrest_InTheList_OnACard_AndOnItsPage()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await _scenario.ImportHairPackAsync(viewModel);

        await AssertShownEverywhereAsync(window, viewModel, Hammer);
        Screenshots.Save(window, "p2.10-08-crest-page");
    }

    [AvaloniaFact]
    public async Task AnAddInWithNoPicture_ShowsTheKey_InTheSamePlaces()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await _scenario.ImportAsync(
            viewModel,
            MockUnixSupport.Path(@"C:\Users\Me\Downloads\Blue.dazip"),
            ("Manifest.xml", """<?xml version="1.0"?><AddInItem UID="blue_uid" Name="Blue" /> """),
            ("Contents/addins/blue_uid/module/data.erf", "blue"));

        await AssertShownEverywhereAsync(window, viewModel, Key);
    }

    private static async Task AssertShownEverywhereAsync(Window window, MainWindowViewModel viewModel, string mark)
    {
        viewModel.SelectedPage = MainWindowViewModel.ModsPage;
        window.UpdateLayout();
        AssertShown<LibraryPanel>(window, mark, ModCrests.RowSize);

        await viewModel.ModsTab.Layout.ShowCardsCommand.ExecuteAsync(null);
        window.UpdateLayout();
        AssertShown<LibraryPanel>(window, mark, ModCrests.PageSize);

        viewModel.ModsTab.Library.About.OpenCommand.Execute(viewModel.Library.Mods.Single());
        window.UpdateLayout();
        AssertShown<AboutModPanel>(window, mark, ModCrests.PageSize);
    }

    // The one crest on that panel, found at the size it was drawn for and shown at that size.
    private static void AssertShown<TPanel>(Window window, string mark, int size)
        where TPanel : Control
    {
        var panel = window.GetVisualDescendants().OfType<TPanel>().Single(found => found.IsEffectivelyVisible);
        var crest = panel.GetVisualDescendants().OfType<TintedMask>().Single(mask => mask.IsEffectivelyVisible);

        Assert.Equal(mark, crest.Mark);
        Assert.Equal((size, (double)size, (double)size), (crest.Size, crest.Bounds.Width, crest.Bounds.Height));
        Assert.Equal(size, crest.Source!.PixelSize.Width);
        Assert.NotNull(crest.Brush);
    }
}
