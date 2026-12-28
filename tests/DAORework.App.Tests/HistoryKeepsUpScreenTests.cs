using System.Collections.Specialized;
using System.IO.Abstractions.TestingHelpers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;
using Xunit;
using static DAORework.App.Tests.HistoryScreenTests;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>
/// History keeps up (P2.11-11, the second review of #411): shown while a tab is read, straight after an undo, with a
/// name long enough to wrap, and after an undo that's cancelled.
/// </summary>
public sealed class HistoryKeepsUpScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly HomeScenario _home;

    public HistoryKeepsUpScreenTests()
    {
        _home = new HomeScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task ShownWhileATabIsRead_ShowKeepsItsKind_AndTheListStaysWhole()
    {
        var (window, viewModel) = await OpenWithThreeChangesAsync(_home);
        var history = viewModel.Home.History;
        history.Show = history.ShowChoices[1]; // Mods alone.
        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        Settle(window);
        var mods = viewModel.ModsTab.Changes;
        mods.IsBusy = true; // Being read as the player comes back, its list cleared for now.
        mods.Backups.Clear();

        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        Settle(window);

        Assert.Same(history.ShowChoices[1], history.Show);
        Assert.Equal(["Turned on Red Boots", "Turned on Hair Pack"], Texts(history));

        await mods.RefreshAsync(); // The read ends.
        Settle(window);

        Assert.Same(history.ShowChoices[1], history.Show);
        Assert.Equal(["Everything (3)", "Mods (2)", "Fixes (1)", "Saves (0)"], history.ShowChoices.Select(c => c.Label));
        Assert.Equal(["Turned on Red Boots", "Turned on Hair Pack"], Texts(history));
    }

    [AvaloniaFact]
    public async Task AnUndo_IsShownOnceItsTabIsRead_BeforeTheLibrary_AndTheListIsBuiltOnce()
    {
        var (window, viewModel) = await OpenWithThreeChangesAsync(_home);
        var history = viewModel.Home.History;
        var mods = viewModel.ModsTab.Changes;
        var after = mods.AfterChangeAsync!; // ! The Mods tab reads the Library and the rest again after an undo.
        List<string>? meanwhile = null;
        mods.AfterChangeAsync = token =>
        {
            meanwhile = [.. Texts(history), .. history.ShowChoices.Select(c => c.Label)];
            return after(token);
        };
        var built = 0;
        history.Days.CollectionChanged += (_, e) => built += e.Action == NotifyCollectionChangedAction.Reset ? 1 : 0;

        await PressAsync(window, UndoButtons(window)[2], () => mods.Question is not null);
        await mods.Question!.Confirm.ExecuteAsync(null);
        await viewModel.CheckingGame;

        Assert.Equal(["Turned on 4 GB patch", "Everything (1)", "Mods (0)", "Fixes (1)", "Saves (0)"], meanwhile);
        Assert.Equal("Undid 2 changes.", history.Message);
        Assert.Equal(1, built);
        Assert.Equal(["Turned on 4 GB patch"], Texts(history));
    }

    [AvaloniaFact]
    public async Task ALongName_Wraps_AndEachDoorIsStillJoined()
    {
        const string name = "Red Boots of the Grey Wardens, Remade in Every Colour the Chantry Allows, and a Few More It Would Rather Not Hear About, Worn from Ostagar to Denerim";
        var (window, viewModel) = await _home.OpenAsync(); // Hair Pack is on.
        await _home.Mods.ImportAsync(viewModel, MockUnixSupport.Path($@"C:\Users\Me\Downloads\{name}.zip"), ("red_boots.dds", "DDS boots"));
        await _home.Mods.ActivateAsync(viewModel, name);
        await viewModel.Fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);
        await viewModel.Fixes.Change.ApplyCommand.ExecuteAsync(null);
        await viewModel.CheckingGame;
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        (window.Width, window.Height) = (720, 480); // The window's least size, so it wraps the most.
        Settle(window);

        var words = window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == $"Turned on {name}");
        Assert.True(words.Bounds.Height > 40, $"The name is {words.Bounds.Height} high, no taller than its door.");
        var said = BoundsIn(window, (Control)words.Parent!); // ! A row's words are in its StackPanel.
        var door = BoundsIn(window, Doors(window)[1]);
        Assert.Equal(said.Center.Y, door.Center.Y, 1); // Level with its words, with the threads above and below.
        DoorsAreJoined(window);
        Screenshots.Save(window, "history-long-name");
    }

    [AvaloniaFact]
    public async Task ACancelledUndo_PutsTheBarsBack()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel) = await OpenWithThreeChangesAsync(_home);
        var history = viewModel.Home.History;
        (history.LiftGap, history.LiftTime) = (TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(20));
        var changes = viewModel.ModsTab.Changes;
        var lift = changes.BeforeUndoAsync!; // ! History set it when it began to follow the Mods tab.
        var lifted = 0;
        changes.BeforeUndoAsync = async chain =>
        {
            await lift(chain);
            lifted = history.Days.SelectMany(d => d.Rows).Count(row => row.IsLifting);
            throw new OperationCanceledException(); // As when the window closes part way.
        };
        var rows = history.Days.SelectMany(d => d.Rows).ToList();

        await PressAsync(window, UndoButtons(window)[2], () => changes.Question is not null);
        await changes.Question!.Confirm.ExecuteAsync(null);

        Assert.Equal(2, lifted);
        Assert.False(changes.IsError);
        Assert.All(rows, row => Assert.False(row.IsLifting));
    }

    private static List<string> Texts(HistoryViewModel history) => [.. history.Days.SelectMany(d => d.Rows).Select(r => r.Text)];
}
