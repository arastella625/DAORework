using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using DAORework.App.Controls;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Safety;
using Microsoft.Extensions.Logging.Abstractions;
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
        Assert.Equal(viewModel.ModsTab.Filter.VisibleMods, viewModel.ModsTab.Cards.Rows.SelectMany(r => r.Mods)); // The search narrows the cards too.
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
    public async Task TheButtons_SwitchTheLayout_AndACardsOwnSwitch_ShowsThePreview()
    {
        var (window, viewModel) = await new RealScaleScenario(_host).OpenAsync();
        ModsTabScenario.Show<LibraryPanel>(window);
        Press(Named<RadioButton>(window, "ShowAsCards"));
        await viewModel.ModsTab.Layout.ShowCardsCommand.ExecutionTask!;
        window.UpdateLayout();
        Assert.True(viewModel.ModsTab.Layout.AsCards);

        var off = viewModel.ModsTab.Filter.VisibleMods.First(m => !m.IsActive && !m.RunsInGame);
        var card = window.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "CardName" && b.DataContext == off).FindLogicalAncestorOfType<Card>()!;
        var turnOn = card.GetLogicalDescendants().OfType<Button>().First(b => b.Classes.Contains("switch") && b.IsVisible);
        Press(turnOn);
        await viewModel.ModsTab.Activation.ActivateCommand.ExecutionTask!;
        Assert.Equal($"Turn on {off.Title}", viewModel.ModsTab.Activation.Preview.Title);

        Press(Named<RadioButton>(window, "ShowAsList"));
        await viewModel.ModsTab.Layout.ShowListCommand.ExecutionTask!;
        Assert.False(viewModel.ModsTab.Layout.AsCards);
        Assert.Empty(viewModel.ModsTab.Cards.Rows); // No cards are built while List shows.
    }

    [AvaloniaFact]
    public async Task QuickClicks_SaveTheLastOne()
    {
        var (_, viewModel) = await new RealScaleScenario(_host).OpenAsync();
        var layout = viewModel.ModsTab.Layout;

        var saves = new[] { layout.ShowCardsCommand.ExecuteAsync(null), layout.ShowListCommand.ExecuteAsync(null), layout.ShowCardsCommand.ExecuteAsync(null) };
        await Task.WhenAll(saves);

        Assert.True(layout.AsCards);
        Assert.True((await _host.Resolve<IPreferencesStore>().LoadAsync(TestContext.Current.CancellationToken)).Value.ModsAsCards);
    }

    [AvaloniaFact]
    public async Task BackToYourMods_ComesBackToTheCard()
    {
        var (window, viewModel) = await new RealScaleScenario(_host).OpenAsync();
        await viewModel.ModsTab.Layout.ShowCardsCommand.ExecuteAsync(null);
        ModsTabScenario.Show<ModsListPanel>(window);
        window.UpdateLayout();
        var mod = viewModel.ModsTab.Filter.VisibleMods[^1];

        viewModel.ModsTab.Library.About.OpenCommand.Execute(mod);
        Dispatcher.UIThread.RunJobs();
        viewModel.ModsTab.Library.About.CloseCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();

        var focused = Assert.IsType<Button>(TopLevel.GetTopLevel(window)!.FocusManager!.GetFocusedElement());
        Assert.Equal("CardName", focused.Name);
        Assert.Same(mod, focused.DataContext);
    }

    [Fact]
    public void TheCards_FitTheWidth_InRows()
    {
        var mods = new RowList<LibraryModRow>();
        mods.ReplaceAll(Enumerable.Range(0, 10).Select(i => LibraryModRow.From(
            new LibraryEntry(new LibraryMod($"m{i}", $"Mod {i}", ModKind.Override, [], null), "m.zip", "sha", DateTimeOffset.UnixEpoch),
            Result.Failure<DownloadCheck>(new Error(DiagnosticCodes.ModImportInvalid, "Not compared.")))));
        var layout = new ModsLayoutViewModel(null!, null!, NullLogger<ModsLayoutViewModel>.Instance);
        var cards = new ModCardRows(mods, layout);
        Assert.Empty(cards.Rows);

        typeof(ModsLayoutViewModel).GetProperty(nameof(layout.AsCards))!.SetValue(layout, true);
        cards.FitTo(ModCardRows.CardWidth * 4.5);

        Assert.Equal([4, 4, 2], cards.Rows.Select(r => r.Mods.Count));
        Assert.Same(cards.Rows[2], cards.RowOf(mods[9]));
    }

    private static void Press(Button button) => button.Command!.Execute(button.CommandParameter);

    private static T Named<T>(Window window, string name)
        where T : Control => window.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
}
