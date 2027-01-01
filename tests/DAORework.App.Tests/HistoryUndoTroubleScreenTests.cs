using System.Collections.Specialized;
using System.IO.Abstractions.TestingHelpers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using DAORework.App.ViewModels;
using DAORework.Core.Common;
using Xunit;
using static DAORework.App.Tests.HistoryScreenTests;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>
/// What History says when an undo doesn't go as asked (P2.11-11, the review of #411): one that stops part way, files the
/// player changed, a change made while the sheet was open, a change that stopped, and an undo that throws.
/// </summary>
public sealed class HistoryUndoTroubleScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly HomeScenario _home;

    public HistoryUndoTroubleScreenTests()
    {
        _home = new HomeScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task OneThatStopsPartWay_SaysWhatWent_AndListsWhatStands()
    {
        var (window, viewModel) = await _home.OpenAsync(); // Hair Pack is on.
        await viewModel.ModsTab.Activation.DeactivateCommand.ExecuteAsync(viewModel.Library.Mods.Single());
        await viewModel.ModsTab.Activation.ApplyCommand.ExecuteAsync(null);
        await _home.Mods.ImportAsync(viewModel, MockUnixSupport.Path(@"C:\Users\Me\Downloads\Red Boots.zip"), ("red_boots.dds", "DDS boots"));
        await _home.Mods.ActivateAsync(viewModel, "Red Boots");
        await viewModel.CheckingGame;
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        Settle(window);
        await PressAsync(window, UndoButtons(window)[1], () => viewModel.ModsTab.Changes.Question is not null);
        foreach (var copy in _host.FileSystem.AllFiles.Where(f => f.StartsWith(_host.LibraryDirectory, StringComparison.Ordinal) && f.EndsWith("hair_pack.dds", StringComparison.Ordinal)).ToList())
        {
            _host.FileSystem.File.Delete(copy); // Still in the Library, but its file is gone: Red Boots goes, then Hair Pack can't come back.
        }

        await viewModel.ModsTab.Changes.Question!.Confirm.ExecuteAsync(null);
        await viewModel.CheckingGame;
        Settle(window);

        var said = Shown<TextBlock>(window, "HistoryStatus").Text;
        Assert.StartsWith("Couldn't undo it", said, StringComparison.Ordinal);
        Assert.Contains("The 1 change made after it was undone first.", said, StringComparison.Ordinal);
        Assert.DoesNotContain("Nothing was changed", said, StringComparison.Ordinal);
        Assert.Equal(["Turned off Hair Pack", "Turned on Hair Pack"], viewModel.Home.History.Days.SelectMany(d => d.Rows).Select(r => r.Text));
        Assert.All(viewModel.Home.History.Days.SelectMany(d => d.Rows), row => Assert.False(row.IsLifting));
    }

    [AvaloniaFact]
    public async Task FilesThePlayerChanged_AreNamed_AsTheyreKept()
    {
        var (window, viewModel) = await OpenWithThreeChangesAsync(_home);
        var overrideFolder = GamePaths.OverrideDirectory(_home.Mods.DocumentsDirectory);
        var boots = _host.FileSystem.AllFiles.Single(f => f.StartsWith(overrideFolder, StringComparison.Ordinal) && f.EndsWith("red_boots.dds", StringComparison.Ordinal));
        _host.FileSystem.AddFile(boots, new MockFileData("DDS boots, painted blue")); // Changed by hand since.

        await PressAsync(window, UndoButtons(window)[2], () => viewModel.ModsTab.Changes.Question is not null);
        await PressAsync(window, "ConfirmQuestionButton", () => viewModel.Home.History.Message is not null && !viewModel.ModsTab.Changes.IsBusy);
        await viewModel.CheckingGame;

        Assert.StartsWith("Undid 2 changes. Left as they are, since they changed afterwards: ", viewModel.Home.History.Message, StringComparison.Ordinal);
        Assert.Contains("red_boots.dds", viewModel.Home.History.Message, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public async Task AChangeMadeWhileAsked_StopsTheUndo_ChangingNothing()
    {
        var (window, viewModel) = await OpenWithThreeChangesAsync(_home);
        await PressAsync(window, UndoButtons(window)[2], () => viewModel.ModsTab.Changes.Question is not null);
        var question = viewModel.ModsTab.Changes.Question!;
        Assert.Equal("Undo 2 changes", question.Title);
        await _home.Mods.ImportAsync(viewModel, MockUnixSupport.Path(@"C:\Users\Me\Downloads\Blue Cape.zip"), ("blue_cape.dds", "DDS cape"));
        await _home.Mods.ActivateAsync(viewModel, "Blue Cape"); // As the CLI, or a second window, might.

        await question.Confirm.ExecuteAsync(null);
        await viewModel.CheckingGame;

        Assert.StartsWith("Couldn't undo it: That change can't be undone from here any more.", viewModel.Home.History.Message, StringComparison.Ordinal);
        Assert.Equal(["Turned on Blue Cape", "Turned on 4 GB patch", "Turned on Red Boots", "Turned on Hair Pack"], viewModel.Home.History.Days.SelectMany(d => d.Rows).Select(r => r.Text));
        Assert.Single(_home.Mods.DeployedHair());
    }

    [AvaloniaFact]
    public async Task WhileAChangeIsStopped_NothingCanBeUndone()
    {
        var (window, viewModel) = await OpenWithThreeChangesAsync(_home);

        viewModel.Fixes.Status.ChangeUnfinished = true;
        Settle(window);
        Assert.All(UndoButtons(window), button => Assert.False(button.IsEffectivelyEnabled));

        viewModel.Fixes.Status.ChangeUnfinished = false;
        Settle(window);
        Assert.All(UndoButtons(window), button => Assert.True(button.IsEffectivelyEnabled));
    }

    [AvaloniaFact]
    public async Task AnUndoThatThrows_PutsTheBarsBack()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel) = await OpenWithThreeChangesAsync(_home);
        var history = viewModel.Home.History;
        (history.LiftGap, history.LiftTime) = (TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(20));
        var changes = viewModel.ModsTab.Changes;
        var lift = changes.BeforeUndoAsync!; // ! History set it when it began to follow the Mods tab.
        changes.BeforeUndoAsync = async chain =>
        {
            await lift(chain);
            throw new IOException("The disk went away."); // Nothing after it runs, so nothing is read again.
        };
        var rows = history.Days.SelectMany(d => d.Rows).ToList();

        await PressAsync(window, UndoButtons(window)[2], () => changes.Question is not null);
        await changes.Question!.Confirm.ExecuteAsync(null);

        Assert.True(history.IsError);
        Assert.All(rows, row => Assert.False(row.IsLifting));
    }

    [AvaloniaFact]
    public async Task AReRead_BuildsTheListOnce()
    {
        var (window, viewModel) = await OpenWithThreeChangesAsync(_home);
        var built = 0;
        viewModel.Home.History.Days.CollectionChanged += (_, e) => built += e.Action == NotifyCollectionChangedAction.Reset ? 1 : 0;
        _host.Clock.Ahead = TimeSpan.FromHours(3); // So each time is said anew: a read that finds nothing new builds nothing.

        await viewModel.ModsTab.Changes.RefreshAsync();

        Assert.Equal(1, built);
        Assert.Equal(3, viewModel.Home.History.Days.SelectMany(d => d.Rows).Count());
    }

    [AvaloniaFact]
    public async Task ShownAgain_TheDaysAreAsOfNow()
    {
        var (window, viewModel) = await OpenWithThreeChangesAsync(_home);
        Assert.Equal("Today", viewModel.Home.History.Days[0].Name);

        _host.Clock.Ahead = TimeSpan.FromDays(2); // Left open, and looked at again two days on.
        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        Settle(window);
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        Settle(window);

        Assert.NotEqual("Today", viewModel.Home.History.Days[0].Name);
        Assert.DoesNotContain(viewModel.Home.History.Days[0].Rows, row => row.Time == "Just now");
    }
}
