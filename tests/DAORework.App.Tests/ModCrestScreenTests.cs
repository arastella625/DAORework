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
        Assert.Equal(ModCrests.All.Count, ModCrests.All.Values.Distinct().Count());
    }

    [AvaloniaFact]
    public void EveryCrest_IsFoundAndTinted_InEveryLook() =>
        MarkSheet.SaveInEveryLook("p2.10-08-crests", new[] { ModCrests.RowSize, ModCrests.PageSize }.SelectMany(size => ModCrests.All.Values.Select(mark => (mark, size, ModCrests.Tint))));

    [AvaloniaFact]
    public async Task AModWithNoPicture_ShowsItsKindsCrest_InTheList_OnACard_AndOnItsPage()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await _scenario.ImportHairPackAsync(viewModel);
        viewModel.SelectedPage = MainWindowViewModel.ModsPage;
        ModsTabScenario.Show<LibraryPanel>(window);
        window.UpdateLayout();
        AssertShown(window, ModCrests.RowSize);

        await viewModel.ModsTab.Layout.ShowCardsCommand.ExecuteAsync(null);
        window.UpdateLayout();
        AssertShown(window, ModCrests.PageSize);

        viewModel.ModsTab.Library.About.OpenCommand.Execute(viewModel.Library.Mods.Single());
        window.UpdateLayout();
        AssertShown(window, ModCrests.PageSize);
        Screenshots.Save(window, "p2.10-08-crest-page");
    }

    // The one crest on screen: the hammer, found at the size it was drawn for, and shown at that size.
    private static void AssertShown(Window window, int size)
    {
        var crest = window.GetVisualDescendants().OfType<TintedMask>().Single(mask => mask.IsEffectivelyVisible);

        Assert.Equal(Hammer, crest.Mark);
        Assert.Equal((size, (double)size, (double)size), (crest.Size, crest.Bounds.Width, crest.Bounds.Height));
        Assert.Equal(size, crest.Source!.PixelSize.Width);
        Assert.NotNull(crest.Brush);
    }
}
