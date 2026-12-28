using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using Xunit;
using static DAORework.App.Tests.ArrangeScenario;
using static DAORework.App.Tests.HomeScenario;
using static DAORework.App.Tests.SavesPutBackScenario;

namespace DAORework.App.Tests;

/// <summary>A put-back in History with its <i>Undo</i>, and the two ways out on Saves of one that stopped (ADR-0068 §3, §4).</summary>
public sealed class SavesHistoryScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly SavesPutBackScenario _scenario;

    public SavesHistoryScreenTests()
    {
        _scenario = new SavesPutBackScenario(_host);
        FriendlyTimeConverter.Clock = TimeProvider.System; // As the app does when it starts.
    }

    public void Dispose()
    {
        FriendlyTimeConverter.Clock = null;
        _host.Dispose();
    }

    [AvaloniaFact]
    public async Task Undo_InHistory_AsksFirst_ThenGivesBackExactlyWhatThereWas()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        Settle(window);
        Assert.True(Shown<Control>(window, "NoChangesYet").IsEffectivelyVisible);
        viewModel.SelectedPage = MainWindowViewModel.SavesPage;
        await PageReadAsync(window, viewModel);
        await AskAsync(window, viewModel);
        await AgreeAsync(window, viewModel);
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        Settle(window);
        Assert.StartsWith("Put back your saves from Today, ", Assert.Single(HistoryLines(window)), StringComparison.Ordinal);
        Screenshots.Save(window, "history-saves-put-back");

        await PressAsync(window, Assert.Single(HistoryScreenTests.UndoButtons(window)), () => viewModel.Saves.PutBack is { Question: not null, IsBusy: false });

        Assert.Equal("Put back the saves you had before", Shown<TextBlock>(window, "PutBackTitle").Text);
        Assert.Contains("1 save that came back goes away again.", viewModel.Saves.PutBack.Question!.Lines); // Just waited for.
        Assert.Equal(After, _scenario.Saves);
        Screenshots.Save(window, "history-undo-saves-sheet");

        await AgreeAsync(window, viewModel);

        Assert.Equal(Before, _scenario.Saves);
        Assert.StartsWith("Your saves are as they were before.", viewModel.Saves.PutBack.StatusMessage, StringComparison.Ordinal);
        Settle(window);
        Assert.Equal(["Put back the saves you had before"], HistoryLines(window));
        Assert.Single(HistoryScreenTests.UndoButtons(window));
        Assert.Equal(3, viewModel.Saves.Backups.Count); // The two taken first are still backups.
        Screenshots.Save(window, "history-saves-undone");

        // The line left is the undo's own, and undoing that brings the backup's saves back.
        await PressAsync(window, Assert.Single(HistoryScreenTests.UndoButtons(window)), () => viewModel.Saves.PutBack is { Question: not null, IsBusy: false });
        await AgreeAsync(window, viewModel);
        Assert.Equal(After, _scenario.Saves);
        Assert.Single(viewModel.Saves.History.Changes);
    }

    [AvaloniaFact]
    public async Task Undo_WithNothingToDo_StillTakesItsLineOutOfHistory()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await AskAsync(window, viewModel);
        await AgreeAsync(window, viewModel);
        _scenario.Save("QuickSave", New); // The player saves the same again.
        _scenario.Save("Slot_1", New);
        _scenario.Remove("Slot_2");
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        Settle(window);

        await PressAsync(window, Assert.Single(HistoryScreenTests.UndoButtons(window)), () => viewModel.Saves.PutBack is { Question: not null, IsBusy: false });

        Assert.Equal(["Your saves are already as they were before it.", "None of your saves change. Its line in History goes away."], viewModel.Saves.PutBack.Question!.Lines); // Just waited for.
        Assert.Equal("Remove from History", Shown<Button>(window, "ConfirmPutBackButton").Content);
        Screenshots.Save(window, "history-undo-nothing-to-do");
        await AgreeAsync(window, viewModel);

        Assert.Equal("Your saves are as they were before.", viewModel.Saves.PutBack.StatusMessage);
        Assert.Empty(viewModel.Saves.History.Changes);
        Assert.Equal(Before, _scenario.Saves);
        Assert.Equal(2, viewModel.Saves.Backups.Count); // None was made for it.
    }

    [AvaloniaFact]
    public async Task Undo_OfAnOlderOne_WarnsThatTheNewerGoesToo()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await AskAsync(window, viewModel);
        await AgreeAsync(window, viewModel);
        _scenario.Save("QuickSave", "played on");
        await viewModel.Saves.RefreshCommand.ExecuteAsync(null);
        await PageReadAsync(window, viewModel);
        await AskAsync(window, viewModel);
        await AgreeAsync(window, viewModel);
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        window.Height = 800;
        Settle(window);

        await PressAsync(window, HistoryScreenTests.UndoButtons(window)[^1], () => viewModel.Saves.PutBack is { Question: not null, IsBusy: false });

        Assert.Equal("You've put saves back again since then. This goes back to before that too.", viewModel.Saves.PutBack.Question!.Lines[0]); // Just waited for.
        Screenshots.Save(window, "history-undo-an-older-one");
        await AgreeAsync(window, viewModel);
        Assert.Equal(Before, _scenario.Saves);
    }

    [AvaloniaFact]
    public async Task WithItsBackupGone_HistorySaysSo_AndOffersNoUndo()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await AskAsync(window, viewModel);
        await AgreeAsync(window, viewModel);
        _host.FileSystem.File.Delete(viewModel.Saves.Backups[^1].Backup.Path);

        await viewModel.Saves.RefreshCommand.ExecuteAsync(null);
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        Settle(window);

        Assert.Empty(HistoryScreenTests.UndoButtons(window));
        Assert.True(Assert.Single(viewModel.Saves.History.Changes).BackupRemoved);
    }

    [AvaloniaTheory]
    [InlineData("FinishPutBackButton", true, "Your saves are all back.")]
    [InlineData("GoBackButton", false, "Your saves are as they were before.")]
    public async Task OneThatStopped_IsAllThatCanBePressed_AndEachWayOutSettlesIt(string button, bool finished, string said)
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await _scenario.StopAfterAsync(window, viewModel, files: 1);

        Assert.True(Shown<Control>(window, "PutBackUnfinished").IsEffectivelyVisible);
        Assert.False(Named<Control>(window, "SavesStateCard").IsEffectivelyVisible);
        Assert.All(RowButtons(window, "PutBack"), row => Assert.False(row.IsEffectivelyEnabled));
        Screenshots.Save(window, "saves-put-back-unfinished");
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        Settle(window);
        Assert.True(Shown<TextBlock>(window, "SettleOnSaves").IsEffectivelyVisible);
        Assert.Empty(HistoryScreenTests.UndoButtons(window));
        viewModel.SelectedPage = MainWindowViewModel.SavesPage;
        await PageReadAsync(window, viewModel);

        await PressAsync(window, button, () => viewModel.Saves.PutBack.Question is not null);
        Settle(window);
        await AgreeAsync(window, viewModel);

        Assert.Equal(finished ? After : Before, _scenario.Saves);
        Assert.Equal(said, viewModel.Saves.PutBack.StatusMessage);
        Assert.False(Named<Control>(window, "PutBackUnfinished").IsEffectivelyVisible);
        Assert.True(Shown<Control>(window, "SavesStateCard").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task OneThatStopped_IsStillAskedAbout_WhenDAOReworkOpensAgain()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await _scenario.StopAfterAsync(window, viewModel, files: 2);

        await viewModel.Saves.LoadAsync("Default", TestContext.Current.CancellationToken); // As opening does.
        Settle(window);

        Assert.True(Shown<Button>(window, "FinishPutBackButton").IsEffectivelyEnabled);
    }

    // Each line's own words, as they show.
    private static List<string?> HistoryLines(Window window) =>
        [.. Named<ItemsControl>(window, "HistoryDays").GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.Text?.StartsWith("Put back", StringComparison.Ordinal) == true).Select(t => t.Text)];
}
