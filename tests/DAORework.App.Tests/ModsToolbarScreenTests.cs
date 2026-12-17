using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Mods.Adoption;
using Xunit;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>The list on Mods with its tiles and toolbar, at the size of a real library (P2.11-09, ADR-0066 §3 and §9).</summary>
public sealed class ModsToolbarScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();

    public void Dispose() => _host.Dispose();

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Tab_GoesThroughEveryMod_AndBack(bool asCards)
    {
        var (window, viewModel) = await OpenAsync();
        if (asCards)
        {
            await viewModel.ModsTab.Layout.ShowCardsCommand.ExecuteAsync(null);
            Settle(window);
        }

        var mods = viewModel.ModsTab.Filter.VisibleMods.Select(m => m.Title).ToList();
        (asCards ? Shown<RadioButton>(window, "ShowAsCards") : Shown<WrapPanel>(window, "LibrarySelectionBar").Children.Last(c => c.IsVisible)).Focus(NavigationMethod.Tab);

        Assert.Equal(mods, Through(window, RawInputModifiers.None));
        Assert.IsNotType<LibraryModRow>(Focused(window).DataContext); // And on, past the last.

        mods.Reverse();
        Assert.Equal(mods, Through(window, RawInputModifiers.Shift));
        Assert.True(Focused(window).FindAncestorOfType<LibraryPanel>() is not null, "Shift+Tab goes on to the toolbar, above the first.");
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ScrolledAwayFrom_TheModKeepsTheKeyboard_AndTabGoesOnFromIt(bool asCards)
    {
        var (window, viewModel) = await OpenAsync();
        if (asCards)
        {
            await viewModel.ModsTab.Layout.ShowCardsCommand.ExecuteAsync(null);
            Settle(window);
        }

        var mods = viewModel.ModsTab.Filter.VisibleMods;
        var (name, list) = asCards ? ("CardName", "LibraryCards") : ("ModDetails", "LibraryMods");
        window.GetVisualDescendants().OfType<Button>().First(b => b.Name == name && b.DataContext == mods[0]).Focus(NavigationMethod.Tab);
        Settle(window);

        var shown = Shown<ItemsControl>(window, list);
        var page = shown.FindAncestorOfType<ScrollViewer>()!; // The page scrolls, not the list.
        page.Offset = new Vector(0, page.Offset.Y + (shown.Bounds.Height / 2)); // Where other rows are built in place of the first.
        Settle(window);
        Settle(window);
        Assert.Same(mods[0], Focused(window).DataContext);

        Press(window, PhysicalKey.Tab);
        Assert.Same(mods[0], Focused(window).DataContext); // Its switch,
        Press(window, PhysicalKey.Tab);
        Assert.Same(mods[1], Focused(window).DataContext); // and then the next mod.
    }

    [AvaloniaFact]
    public async Task Show_IsOneList_AndAlwaysHasALinePicked()
    {
        var (window, viewModel) = await OpenAsync();
        var filter = viewModel.ModsTab.Filter;
        var box = Shown<ComboBox>(window, "ModShowBox");
        Assert.Equal(["All", "On", "Off", "Needs a look", "Found in your game"], box.Items.Cast<ModShowChoice>().Select(c => c.Label[..c.Label.LastIndexOf(" (", StringComparison.Ordinal)]));

        var odd = filter.VisibleMods[5];
        odd.CouldBreakQuests = true;
        box.SelectedItem = filter.ShowChoices[ModShowFilter.NeedsALook];
        Settle(window);
        Assert.Contains(odd, filter.VisibleMods);
        Assert.All(filter.VisibleMods, m => Assert.True(m.NeedsALook));
        Assert.Equal($"Needs a look ({filter.VisibleMods.Count})", filter.ShowChoices[ModShowFilter.NeedsALook].Label);

        odd.CouldBreakQuests = false; // Seen to, so it leaves at once.
        Assert.DoesNotContain(odd, filter.VisibleMods);

        viewModel.ModsTab.HandInstalled.Candidates.Add(HandInstalledModRow.From(new InstallOverrideMod("Old Hair", 1, 64)));
        box.SelectedItem = filter.ShowChoices[ModShowFilter.GameFolder];
        viewModel.ModsTab.HandInstalled.Candidates.Remove(viewModel.ModsTab.HandInstalled.Candidates.Last());
        Settle(window);
        Assert.DoesNotContain(filter.ShowChoices[ModShowFilter.GameFolder], box.Items);
        Assert.Same(filter.ShowChoices[ModShowFilter.All], box.SelectedItem);
    }

    [AvaloniaFact]
    public async Task ATile_NarrowsTheList_KeepsTheKeyboard_AndSaysWhatNeedsALook()
    {
        var (window, viewModel) = await OpenAsync();
        var (filter, setup) = (viewModel.ModsTab.Filter, viewModel.ModsTab.Setup);
        var tile = Tile(window, ModKindFilter.AddIns);
        tile.Focus(NavigationMethod.Tab);

        Press(window, PhysicalKey.Enter);

        Assert.Same(tile, Focused(window));
        Assert.All(filter.VisibleMods, m => Assert.True(m.IsAddIn));
        Assert.Equal("Add-ins", Assert.IsType<SetupPart>(Assert.Single(Picked(window)).DataContext).Title);

        filter.VisibleMods.First(m => m.IsActive).CouldBreakQuests = true;
        Assert.Equal("Needs a look", setup.Parts.Single(p => p.Kind == ModKindFilter.AddIns).Status);
        Assert.True(setup.Parts.Single(p => p.Kind == ModKindFilter.RunsInGame).IsReady);

        filter.PickKindCommand.Execute(ModKindFilter.RunsInGame);
        Settle(window);
        Assert.All(filter.VisibleMods, m => Assert.True(m.RunsInGame));
        Assert.False(Find<TextBlock>(window, "NothingMatches").IsVisible);
        filter.ShowOnlyCommand.Execute(ModShowFilter.On);
        Assert.Empty(filter.VisibleMods);
        Assert.True(Find<TextBlock>(window, "NothingMatches").IsVisible); // Nothing was searched for, and the list still says so.
        filter.ShowOnlyCommand.Execute(ModShowFilter.All);
        filter.PickKindCommand.Execute(ModKindFilter.OverrideMods);
        Assert.DoesNotContain(filter.VisibleMods, m => m.RunsInGame || m.IsAddIn);
    }

    [AvaloniaFact]
    public async Task Ticking_SaysHowMany_MovesNoRow_AndClearKeepsTheKeyboard()
    {
        var (window, viewModel) = await OpenAsync();
        var mods = viewModel.ModsTab.Filter.VisibleMods;
        var list = Shown<ItemsControl>(window, "LibraryMods");
        var top = list.TranslatePoint(default, window);
        Assert.False(Find<Button>(window, "ActivateSelectedButton").IsVisible);

        foreach (var mod in mods.Where(m => !m.IsActive).Take(3).Append(mods.First(m => m.IsActive)).ToList())
        {
            mod.IsSelected = true;
        }

        Settle(window);
        Assert.Equal("Turn on 3 selected", Shown<Button>(window, "ActivateSelectedButton").Content);
        Assert.Equal("Turn off 1 selected", Shown<Button>(window, "DeactivateSelectedButton").Content);
        Assert.Equal(top, list.TranslatePoint(default, window));

        Shown<Button>(window, "ClearModsSelectionButton").Focus(NavigationMethod.Tab);
        Press(window, PhysicalKey.Enter);
        Assert.DoesNotContain(mods, m => m.IsSelected);
        Assert.False(Find<Button>(window, "ClearModsSelectionButton").IsVisible);
        Assert.Equal("SelectAllModsButton", Focused(window).Name);
    }

    [AvaloniaFact]
    public async Task TurningOnWhatIsTicked_LeavesTheKeyboardInTheList()
    {
        var (window, viewModel) = await OpenAsync();
        var activation = viewModel.ModsTab.Activation;
        viewModel.Library.Mods.Single(m => m.Title == "Better Lashes").IsSelected = true;
        Settle(window);

        await PressAsync(window, "ActivateSelectedButton", () => activation.Preview.Title is not null && !activation.IsBusy);
        await PressAsync(window, "ApplyPlanButton", () => viewModel.Library.Mods.Single(m => m.Title == "Better Lashes").IsActive && !activation.IsBusy);
        Settle(window);

        Assert.IsType<LibraryModRow>(Focused(window).DataContext);
    }

    [AvaloniaFact]
    public async Task ArrangeAndBack_AndShowEveryKind_KeepTheKeyboard()
    {
        var (window, _) = await OpenAsync();
        Shown<Button>(window, "ArrangeButton").Focus(NavigationMethod.Tab);
        Press(window, PhysicalKey.Enter);
        Assert.Equal("DoneArrangingButton", Focused(window).Name);
        Assert.False(Find<ItemsControl>(window, "KindTiles").IsVisible); // The order needs the room.

        Press(window, PhysicalKey.Enter);
        Assert.Equal("ArrangeButton", Focused(window).Name);

        Shown<Button>(window, "FindProblemModButton").Focus(NavigationMethod.Tab);
        Press(window, PhysicalKey.Enter);
        Shown<Button>(window, "ShowEveryKindButton").Focus(NavigationMethod.Tab);
        Press(window, PhysicalKey.Enter);
        Assert.Equal("ArrangeButton", Focused(window).Name);
    }

    [AvaloniaFact]
    public async Task EveryControl_HasAName()
    {
        var (window, viewModel) = await OpenAsync();

        Assert.Equal("Search your mods", NameOf(Shown<TextBox>(window, "ModSearch")));
        Assert.Equal("Show", NameOf(Shown<ComboBox>(window, "ModShowBox")));
        Assert.Equal("Sort", NameOf(Shown<ComboBox>(window, "ModSortBox")));
        Assert.StartsWith("Add-ins, 3 on", NameOf(Tile(window, ModKindFilter.AddIns)), StringComparison.Ordinal);
        Assert.Equal($"Select {viewModel.ModsTab.Filter.VisibleMods[0].Title}", NameOf(Shown<ItemsControl>(window, "LibraryMods").GetVisualDescendants().OfType<CheckBox>().First()));
    }

    [AvaloniaFact]
    public async Task InTheSmallestWindow_TheToolbarAndTheHintsFitTheirCards()
    {
        var (window, viewModel) = await OpenAsync();
        (window.Width, window.Height) = (720, 480);
        viewModel.ModsTab.Filter.ShowChoice = viewModel.ModsTab.Filter.ShowChoices[ModShowFilter.Found];
        viewModel.Library.Mods[0].IsSelected = true;
        Settle(window);
        foreach (var name in new[] { "FindProblemModButton", "ModSearch", "ShowAsCards", "FoundHint", "SelectionHint" })
        {
            var control = Find<Control>(window, name);
            var card = control.FindAncestorOfType<Controls.Card>()!; // Each is in one.
            Assert.True(control.IsEffectivelyVisible, name);
            Assert.True(control.TranslatePoint(new Point(control.Bounds.Width, 0), card)!.Value.X <= card.Bounds.Width - 12, name);
            Assert.True(control is not TextBlock { TextLayout: { } words } || words.WidthIncludingTrailingWhitespace <= control.Bounds.Width + 1, name);
        }

        Assert.Equal(2, Assert.IsType<UniformGrid>(Find<ItemsControl>(window, "KindTiles").ItemsPanelRoot).Columns);
    }

    // The mods Tab stops at, in order, from the control before the list to the first one after it.
    private static List<string> Through(Window window, RawInputModifiers modifiers)
    {
        var mods = new List<string>();
        for (var presses = 0; presses < 400; presses++)
        {
            window.KeyPressQwerty(PhysicalKey.Tab, modifiers);
            window.KeyReleaseQwerty(PhysicalKey.Tab, modifiers);
            Settle(window);
            if (Focused(window).DataContext is not LibraryModRow mod)
            {
                return mods;
            }

            if (mods.LastOrDefault() != mod.Title)
            {
                mods.Add(mod.Title);
            }
        }

        return mods;
    }

    private static string? NameOf(Control control) => ControlAutomationPeer.CreatePeerForElement(control).GetName();

    private static Button Tile(Window window, ModKindFilter kind) =>
        window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "KindTile" && b.DataContext is SetupPart part && part.Kind == kind);

    private static IEnumerable<Panel> Picked(Window window) => window.GetVisualDescendants().OfType<Panel>().Where(p => p.Name == "PickedTile" && p.IsVisible);

    private static Control Focused(Window window) => Assert.IsAssignableFrom<Control>(window.FocusManager?.GetFocusedElement());

    private static void Press(Window window, PhysicalKey key)
    {
        window.KeyPressQwerty(key, RawInputModifiers.None);
        window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Settle(window);
    }

    private static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenAsync()
    {
        var (window, viewModel) = await new RealScaleScenario(_host).OpenAsync();
        await viewModel.CheckingGame;
        viewModel.SelectedPage = MainWindowViewModel.ModsPage;
        Settle(window);
        return (window, viewModel);
    }
}
