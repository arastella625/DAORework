using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using DAORework.App.Views;
using DAORework.Application.Abstractions;
using Xunit;

namespace DAORework.App.Tests;

/// <summary><i>List | Cards</i> on Mods (ADR-0050 §5, P2.10-06): the same mods as picture cards, remembered.</summary>
public sealed class ModCardsScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task Cards_ShowTheSameMods_WithoutTickBoxes_AndAreRemembered()
    {
        var (window, viewModel) = await new RealScaleScenario(_host).OpenAsync();
        var layout = viewModel.ModsTab.Layout;
        Assert.False(layout.AsCards); // Rows until the player picks cards.

        viewModel.ModsTab.Filter.SearchText = "hair";
        await layout.ShowCardsCommand.ExecuteAsync(null);
        ModsTabScenario.Show<LibraryPanel>(window);
        window.UpdateLayout();
        Screenshots.Save(window, "mod-cards");

        var cards = Named<ItemsControl>(window, "LibraryCards");
        Assert.True(cards.IsEffectivelyVisible);
        Assert.False(Named<ItemsControl>(window, "LibraryMods").IsEffectivelyVisible);
        Assert.Equal(viewModel.ModsTab.Filter.VisibleMods.Count, cards.ItemCount); // The search narrows the cards too.
        Assert.False(Named<StackPanel>(window, "LibrarySelectionBar").IsVisible);
        Assert.True((await _host.Resolve<IPreferencesStore>().LoadAsync(TestContext.Current.CancellationToken)).Value.ModsAsCards);

        await layout.LoadAsync(TestContext.Current.CancellationToken);
        Assert.True(layout.AsCards); // Read again, as at the next start, it stays.

        await layout.ShowListCommand.ExecuteAsync(null);
        window.UpdateLayout();
        Assert.True(Named<StackPanel>(window, "LibrarySelectionBar").IsVisible);
        Assert.False((await _host.Resolve<IPreferencesStore>().LoadAsync(TestContext.Current.CancellationToken)).Value.ModsAsCards);
    }

    [AvaloniaFact]
    public async Task ACardsName_OpensItsPage_AndItsSwitch_ShowsThePreview()
    {
        var (window, viewModel) = await new RealScaleScenario(_host).OpenAsync();
        await viewModel.ModsTab.Layout.ShowCardsCommand.ExecuteAsync(null);
        ModsTabScenario.Show<LibraryPanel>(window);
        window.UpdateLayout();
        var off = viewModel.ModsTab.Filter.VisibleMods.First(m => !m.IsActive && !m.RunsInGame);

        await viewModel.ModsTab.Activation.ActivateCommand.ExecuteAsync(off);
        Assert.Equal($"Turn on {off.Title}", viewModel.ModsTab.Activation.Preview.Title);

        var name = window.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "CardName");
        name.Command!.Execute(name.CommandParameter);
        Assert.True(viewModel.ModsTab.Library.About.IsOpen);
    }

    private static T Named<T>(Window window, string name)
        where T : Control => window.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
}
