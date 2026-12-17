using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using DAORework.App.Controls;
using DAORework.App.ViewModels;
using Xunit;
using static DAORework.App.Tests.HomeScenario;
using static DAORework.App.Tests.ModsListScenario;

namespace DAORework.App.Tests;

/// <summary>What Mods says and where the keyboard is, as the list changes under them (P2.11-09, the review of its list).</summary>
public sealed class ModsListKeepsUpTests : IDisposable
{
    private readonly AppTestHost _host = new();

    public void Dispose() => _host.Dispose();

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnotherModLeavingTheList_LeavesTheKeyboardOnThisOne(bool asCards)
    {
        var (window, viewModel) = await OpenModsAsync(_host);
        window.Height = 900; // Only the rows in sight are built.
        var filter = viewModel.ModsTab.Filter;
        if (asCards)
        {
            await viewModel.ModsTab.Layout.ShowCardsCommand.ExecuteAsync(null);
        }

        var (other, mine) = (filter.VisibleMods[0], filter.VisibleMods[1]);
        other.CouldBreakQuests = mine.CouldBreakQuests = true;
        filter.ShowOnlyCommand.Execute(ModShowFilter.NeedsALook);
        Settle(window);
        NameButton(window, mine, asCards).Focus(NavigationMethod.Tab);

        other.CouldBreakQuests = false;
        Settle(window);

        Assert.DoesNotContain(other, filter.VisibleMods);
        Assert.Same(mine, Focused(window).DataContext);
    }

    [AvaloniaFact]
    public async Task ATileThatSaysSomethingNew_KeepsTheKeyboard()
    {
        var (window, viewModel) = await OpenModsAsync(_host);
        var tile = Tile(window, ModKindFilter.AddIns);
        tile.Focus(NavigationMethod.Tab);

        viewModel.Library.Mods.First(m => m is { IsAddIn: true, IsActive: true }).CouldBreakQuests = true;
        Settle(window);

        Assert.NotSame(tile, Tile(window, ModKindFilter.AddIns)); // It was made again,
        Assert.Same(Tile(window, ModKindFilter.AddIns), Focused(window)); // and has the focus all the same.
    }

    [AvaloniaFact]
    public async Task WhereModsOverlap_HasArrange_AndComesBackToIt()
    {
        var (window, viewModel) = await OpenModsAsync(_host);
        viewModel.ModsTab.Filter.PickKindCommand.Execute(ModKindFilter.CombinedFiles);
        Settle(window);

        Shown<Button>(window, "ArrangeOverlapsButton").Focus(NavigationMethod.Tab);
        Press(window, PhysicalKey.Enter);
        Assert.Equal("DoneArrangingButton", Focused(window).Name);
        Assert.False(Find<Button>(window, "ShowEveryKindButton").IsEffectivelyVisible); // Nothing is narrowed while arranging.

        Press(window, PhysicalKey.Enter);
        Assert.Equal("ArrangeOverlapsButton", Focused(window).Name);

        viewModel.ModsTab.Filter.PickKindCommand.Execute(ModKindFilter.AddIns);
        Settle(window);
        Assert.False(Find<Button>(window, "ArrangeOverlapsButton").IsEffectivelyVisible); // The list has its own.
    }

    [AvaloniaFact]
    public async Task ChangedWhileArranging_TheListComesBackWithNothingUnderIt()
    {
        var (window, viewModel) = await OpenModsAsync(_host);
        var filter = viewModel.ModsTab.Filter;
        filter.ToggleArrangeCommand.Execute(null);
        viewModel.Library.Mods[0].CouldBreakQuests = true; // As saving an order reads the mods again.

        filter.ToggleArrangeCommand.Execute(null);
        Settle(window);

        Assert.NotEmpty(filter.VisibleMods);
        Assert.False(Find<TextBlock>(window, "NothingMatches").IsVisible);
    }

    [AvaloniaFact]
    public async Task FoundInYourGame_ShowsNoneOfYourOwnMods()
    {
        var (window, viewModel) = await OpenModsAsync(_host);
        var filter = viewModel.ModsTab.Filter;

        filter.ShowOnlyCommand.Execute(ModShowFilter.Found);
        Settle(window);
        Assert.False(Find<ItemsControl>(window, "LibraryMods").IsEffectivelyVisible);
        Assert.False(Find<Button>(window, "SelectAllModsButton").IsEffectivelyVisible);
        Assert.NotEmpty(filter.VisibleFound);

        filter.PickKindCommand.Execute(ModKindFilter.RunsInGame); // What's found is an add-in or an override mod.
        Assert.Empty(filter.VisibleFound);
    }

    [AvaloniaFact]
    public async Task TheNumbers_AreOfWhatTheyStandBeside()
    {
        var (window, viewModel) = await OpenModsAsync(_host);
        var (filter, selection, setup) = (viewModel.ModsTab.Filter, viewModel.ModsTab.Selection, viewModel.ModsTab.Setup);
        foreach (var mod in filter.VisibleMods.Where(m => !m.IsActive).Take(2).Append(filter.VisibleMods.First(m => m.IsActive)).ToList())
        {
            mod.IsSelected = true;
        }

        filter.SearchText = "no mod is called this";
        Assert.Empty(filter.VisibleMods);
        Assert.Equal(("Turn on 2 selected", "Turn off 1 selected"), (selection.ActivateLabel, selection.DeactivateLabel)); // Out of sight, and still ticked.

        filter.SearchText = null;
        filter.PickKindCommand.Execute(ModKindFilter.AddIns);
        Assert.Equal($"All ({filter.VisibleMods.Count + filter.VisibleFound.Count})", filter.ShowChoices[ModShowFilter.All].Label); // Of the tile's mods.

        viewModel.Library.Mods.First(m => m is { IsAddIn: true, IsActive: false }).CouldBreakQuests = true;
        Assert.True(setup.Parts.Single(p => p.Kind == ModKindFilter.AddIns).IsReady, "A mod that's off breaks nothing.");
        Settle(window);
    }

    [AvaloniaFact]
    public async Task AScreenReader_HearsTheListNarrow_AndEveryLineOfShow()
    {
        var (window, viewModel) = await OpenModsAsync(_host);
        var filter = viewModel.ModsTab.Filter;
        Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(Find<TextBlock>(window, "KindNote")));
        foreach (var kind in Enum.GetValues<ModKindFilter>().Where(k => k != ModKindFilter.All))
        {
            filter.Kind = kind;
            Assert.False(string.IsNullOrEmpty(filter.KindNote), kind.ToString());
        }

        Assert.All(filter.ShowChoices.Listed, c => Assert.Equal(c.Label, c.ToString()));
        Assert.Contains("drop", ControlAutomationPeer.CreatePeerForElement(Find<Button>(window, "ImportFileButton")).GetHelpText(), StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public async Task TheArrows_AreNotTheListsToAnswer()
    {
        var (window, viewModel) = await OpenModsAsync(_host);
        var name = NameButton(window, viewModel.ModsTab.Filter.VisibleMods[0], asCards: false);

        Assert.Equal((false, null), Shown<RowsAsNeeded>(window, "LibraryMods").GetNext(name, NavigationDirection.Down));
    }

    [Fact]
    public void WithNoModsAtAll_NothingSaysNoneMatch() => Assert.False(new ModListFilter([], []).NothingMatches); // "No mods yet" says it.

    [Fact]
    public void ALineOfShowThatComesBack_GoesInItsOwnPlace()
    {
        var choices = new ModShowChoices();
        choices.Count(ModShowFilter.All, 2);
        choices.Count(ModShowFilter.SharingAddIns, 2);
        choices.Count(ModShowFilter.GameFolder, 1);

        Assert.Equal([ModShowFilter.All, ModShowFilter.GameFolder, ModShowFilter.SharingAddIns], choices.Listed.Select(c => c.Filter));
    }
}
