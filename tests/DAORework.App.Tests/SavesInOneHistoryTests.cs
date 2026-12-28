using System.IO.Abstractions.TestingHelpers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Common;
using Xunit;
using static DAORework.App.Tests.ArrangeScenario;
using static DAORework.App.Tests.HomeScenario;
using static DAORework.App.Tests.SavesPutBackScenario;

namespace DAORework.App.Tests;

/// <summary>Saves put back are in the one History list, among the changes to mods, and are Home's <i>Last change</i> (ADR-0066 §5).</summary>
public sealed class SavesInOneHistoryTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly SavesPutBackScenario _scenario;

    public SavesInOneHistoryTests()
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
    public async Task ModsAndSaves_AreOneList_AndShowKeepsToSaves()
    {
        var (window, viewModel) = await OpenWithModsAndSavesAsync();
        var history = viewModel.Home.History;

        Assert.Equal([HistoryKind.Saves, HistoryKind.Mods, HistoryKind.Mods], Rows(history).Select(r => r.Kind));
        Assert.Equal(["Saves · Just now", "Mods · Just now", "Mods · Just now"], HistoryScreenTests.Unders(window));
        Assert.Equal(["Undo", "Undo", "Undo to here"], Rows(history).Select(r => r.UndoText)); // The saves undo alone, and so does the newest mod.
        Assert.Equal(["Everything (3)", "Mods (2)", "Saves (1)"], history.ShowChoices.Select(c => c.Label));
        HistoryScreenTests.DoorsAreJoined(window);
        Screenshots.Save(window, "history-mods-and-saves");

        history.Show = history.ShowChoices[2];
        Settle(window);

        Assert.StartsWith("Put back your saves from Today, ", Assert.Single(Rows(history)).Text, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public async Task PointingAtAnUndo_NeverLightsAcrossModsAndSaves()
    {
        var (_, viewModel) = await OpenWithModsAndSavesAsync();
        var rows = Rows(viewModel.Home.History);

        viewModel.Home.History.Light(rows[2]); // Undo to here, on the oldest mod.
        Assert.Equal([false, true, true], rows.Select(r => r.IsLit));

        viewModel.Home.History.Light(rows[0]);
        Assert.Equal([true, false, false], rows.Select(r => r.IsLit));
    }

    [AvaloniaFact]
    public async Task HomesLastChange_IsTheSaves_AndItsUndoAsksOnTheirSheet()
    {
        var (window, viewModel) = await OpenWithModsAndSavesAsync();
        var last = viewModel.Home.Last;
        Assert.Equal(Rows(viewModel.Home.History)[0].Text, last.Text);
        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        Settle(window);

        await PressAsync(window, "UndoLastButton", () => viewModel.Saves.PutBack is { Question: not null, IsBusy: false });
        await AgreeAsync(window, viewModel);

        Assert.Equal(Before, _scenario.Saves);
        Assert.Equal("Put back the saves you had before", last.Text); // The undo is a change of its own, and can be undone.
        Assert.True(Shown<Button>(window, "UndoLastButton").IsEffectivelyVisible);
        Assert.False(viewModel.ModsTab.Changes.IsError);
        Assert.StartsWith("Your saves are as they were before.", Shown<TextBlock>(window, "AskedStatus").Text, StringComparison.Ordinal);
        await viewModel.Saves.RefreshCommand.ExecuteAsync(null); // The same change read again doesn't take it away.
        Settle(window);
        Assert.True(Shown<TextBlock>(window, "AskedStatus").IsEffectivelyVisible);
        Assert.Equal(3, Rows(viewModel.Home.History).Count);
    }

    [AvaloniaFact]
    public async Task UndoneInHistory_ItsBarLiftsFirst_AndHistorySaysHowItWent()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel) = await OpenWithModsAndSavesAsync();
        var history = viewModel.Home.History;
        (history.LiftGap, history.LiftTime) = (TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(20));
        var rows = Rows(history);
        List<bool>? lifted = null;
        var whileLifting = new Dictionary<string, string>();
        rows[0].PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(HistoryRow.IsLifting) && lifted is null)
            {
                lifted = [.. rows.Select(r => r.IsLifting)];
                whileLifting = new(_scenario.Saves);
            }
        };

        await PressAsync(window, HistoryScreenTests.UndoButtons(window)[0], () => viewModel.Saves.PutBack is { Question: not null, IsBusy: false });
        await AgreeAsync(window, viewModel);

        Assert.Equal([true, false, false], lifted);
        Assert.Equal(After, whileLifting); // Not a save was touched yet.
        Assert.Equal(Before, _scenario.Saves);
        Assert.Equal("Your saves are as they were before.", history.Message);
        Assert.False(history.IsError);
    }

    [AvaloniaFact]
    public async Task AnUndoTheGameStops_PutsTheBarBack_AndSaysWhy()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel) = await OpenWithModsAndSavesAsync();
        var history = viewModel.Home.History;
        (history.LiftGap, history.LiftTime) = (TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(20));
        await PressAsync(window, HistoryScreenTests.UndoButtons(window)[0], () => viewModel.Saves.PutBack is { Question: not null, IsBusy: false });
        _host.Game.ClosedFor = 0; // The player opens it with the sheet up.

        await AgreeAsync(window, viewModel);

        Assert.True(history.IsError);
        Assert.Equal(viewModel.Saves.PutBack.StatusMessage, history.Message);
        Assert.All(Rows(history), row => Assert.False(row.IsLifting));
        Assert.Equal(After, _scenario.Saves);
    }

    [AvaloniaFact]
    public async Task WithItsBackupGone_ItSaysSo_AndHomeOffersNoUndo()
    {
        var (window, viewModel) = await OpenWithModsAndSavesAsync();
        _host.FileSystem.File.Delete(viewModel.Saves.Backups[^1].Backup.Path);
        await viewModel.Saves.RefreshCommand.ExecuteAsync(null);
        Settle(window);

        Assert.Equal("Its backup was removed.", Assert.Single(window.GetVisualDescendants().OfType<TextBlock>(), t => t.Name == "HistoryNote" && t.IsEffectivelyVisible).Text);
        Assert.Equal(2, HistoryScreenTests.UndoButtons(window).Count);
        Assert.Equal(["Everything (3)", "Mods (2)", "Saves (1)"], viewModel.Home.History.ShowChoices.Select(c => c.Label));

        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        Settle(window);
        Assert.False(viewModel.Home.Last.OffersUndo);
        Assert.False(Named<Button>(window, "UndoLastButton").IsEffectivelyVisible);
        Assert.Equal("Its backup was removed.", Shown<TextBlock>(window, "LastChangeNote").Text);
    }

    [AvaloniaFact]
    public async Task ShowGoesBackToEverything_WhenItsKindHasNoneLeft_WithTwoKindsStillThere()
    {
        var (window, viewModel) = await OpenWithModsAndSavesAsync();
        var history = viewModel.Home.History;
        _host.FileSystem.AddFile(GamePaths.GameExecutable(AppTestHost.InstallDirectory), new MockFileData(FixFixtures.Executable())); // One the patch takes.
        await viewModel.Fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);
        await viewModel.Fixes.Change.ApplyCommand.ExecuteAsync(null);
        await viewModel.CheckingGame;
        Settle(window);
        history.Show = history.ShowChoices[2]; // Fixes alone.
        Settle(window);
        Assert.Equal("Turned on 4 GB patch", Assert.Single(Rows(history)).Text);

        await PressAsync(window, HistoryScreenTests.UndoButtons(window)[0], () => viewModel.Fixes.Status.Question is not null);
        await PressAsync(window, "ConfirmQuestionButton", () => history.Message is not null && !viewModel.Fixes.Status.IsBusy);
        await viewModel.CheckingGame;
        Settle(window);

        Assert.Same(history.ShowChoices[0], history.Show);
        Assert.Same(history.Show, Named<ComboBox>(window, "HistoryShowBox").SelectedItem);
        Assert.Equal(["Everything (3)", "Mods (2)", "Saves (1)"], history.ShowChoices.Select(c => c.Label)); // Fixes has none, so it isn't offered.
        Assert.Equal([HistoryKind.Saves, HistoryKind.Mods, HistoryKind.Mods], Rows(history).Select(r => r.Kind));
    }

    [AvaloniaFact]
    public async Task AnError_Stays_WhenAnotherTabsWordsFade()
    {
        var (_, viewModel) = await OpenWithModsAndSavesAsync();
        var history = viewModel.Home.History;
        var mods = viewModel.ModsTab.Changes;
        (mods.IsError, mods.StatusMessage) = (true, "That mod couldn't be undone.");

        viewModel.Saves.PutBack.StatusMessage = "Your saves are back.";
        viewModel.Saves.PutBack.StatusMessage = string.Empty; // As it fades.
        Assert.Equal(("That mod couldn't be undone.", true), (history.Message, history.IsError));

        (mods.IsError, mods.StatusMessage) = (false, string.Empty); // Asked again.
        Assert.Null(history.Message);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PressedTwice_UndoAsksOnce_AndNothingIsCancelled(bool onHome)
    {
        var (_, viewModel) = await OpenWithModsAndSavesAsync();
        var putBack = viewModel.Saves.PutBack;
        var said = new List<string>();
        putBack.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PageViewModel.StatusMessage))
            {
                said.Add(putBack.StatusMessage);
            }
        };

        for (var press = 0; press < 2; press++)
        {
            if (onHome)
            {
                viewModel.Home.Last.UndoCommand.Execute(null);
            }
            else
            {
                viewModel.Home.History.UndoCommand.Execute(Rows(viewModel.Home.History)[0]);
            }
        }

        await UntilAsync(() => putBack is { Question: not null, IsBusy: false });
        Assert.DoesNotContain("Cancelled.", said);
    }

    [AvaloniaFact]
    public async Task OneThatStopped_HasNoUndoOnHome_WhichSaysWhy()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await _scenario.StopAfterAsync(window, viewModel, files: 1);
        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        Settle(window);

        Assert.False(Named<Button>(window, "UndoLastButton").IsEffectivelyVisible);
        Assert.Equal("Putting saves back didn't finish. Choose what to do on Saves.", Shown<TextBlock>(window, "LastChangeNote").Text);
        Screenshots.Save(window, "home-saves-stopped");
    }

    private static List<HistoryRow> Rows(HistoryViewModel history) => [.. history.Days.SelectMany(d => d.Rows)];

    // Hair Pack turned on, then Red Boots, then the backup's saves put back, with History shown.
    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenWithModsAndSavesAsync()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var mods = new ModsTabScenario(_host);
        foreach (var name in new[] { "Hair Pack", "Red Boots" })
        {
            await mods.ImportAsync(viewModel, MockUnixSupport.Path($@"C:\Users\Me\Downloads\{name}.zip"), ($"{name}.dds", $"DDS {name}"));
            await mods.ActivateAsync(viewModel, name);
        }

        await viewModel.CheckingGame;
        await AskAsync(window, viewModel);
        await AgreeAsync(window, viewModel);
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        Settle(window);
        return (window, viewModel);
    }
}
