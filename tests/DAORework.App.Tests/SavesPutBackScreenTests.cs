using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using DAORework.App.Themes;
using DAORework.App.Views;
using Xunit;
using static DAORework.App.Tests.ArrangeScenario;
using static DAORework.App.Tests.HomeScenario;
using static DAORework.App.Tests.SavesPutBackScenario;

namespace DAORework.App.Tests;

/// <summary><i>Put these saves back</i> on Saves (ADR-0068 §2): asked on a sheet first, done once, and refused in plain words.</summary>
public sealed class SavesPutBackScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly SavesPutBackScenario _scenario;

    public SavesPutBackScreenTests()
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
    public async Task PutTheseSavesBack_SaysWhatItDoes_ThenDoesIt_AndKeepsTheOnesFromBefore()
    {
        var (window, viewModel) = await _scenario.OpenAsync();

        await AskAsync(window, viewModel);

        Assert.Equal("Put these saves back", Shown<TextBlock>(window, "PutBackTitle").Text);
        Assert.StartsWith("Backed up Today, ", Shown<TextBlock>(window, "PutBackWhen").Text, StringComparison.Ordinal);
        Assert.Contains("Your quick save goes back to this backup's.", viewModel.Saves.PutBack.Question!.Lines); // AskAsync waited for it.
        Assert.Contains("1 save in Slot 1 is replaced.", viewModel.Saves.PutBack.Question.Lines);
        Assert.Equal(Before, _scenario.Saves);
        Screenshots.Save(window, "saves-put-back-sheet");

        viewModel.Saves.PutBack.ShowDetails = true;
        Settle(window);
        Assert.True(Shown<ItemsControl>(window, "PutBackDetails").IsEffectivelyVisible);
        Screenshots.Save(window, "saves-put-back-details");

        await AgreeAsync(window, viewModel);

        Assert.Equal(After, _scenario.Saves);
        Assert.Null(viewModel.Saves.PutBack.Question);
        Assert.Equal("Your saves are back. You can undo it in History.", Shown<TextBlock>(window, "PutBackStatus").Text);
        Assert.Equal([true, false], viewModel.Saves.Backups.Select(row => row.IsBeforePutBack));
        Screenshots.Save(window, "saves-put-back-done");
    }

    [AvaloniaFact]
    public async Task Cancel_ChangesNothing_AndSaysSo()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await AskAsync(window, viewModel);

        await PressAsync(window, "CancelPutBackButton");

        Assert.Null(viewModel.Saves.PutBack.Question);
        Assert.Equal("Nothing was changed.", viewModel.Saves.PutBack.StatusMessage);
        Assert.Equal(Before, _scenario.Saves);
        Assert.Single(viewModel.Saves.Backups);
    }

    [AvaloniaFact]
    public async Task PressingAgainAndAgain_DoesItOnce()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var putBack = viewModel.Saves.PutBack;
        var row = viewModel.Saves.Backups[0];
        var asking = putBack.AskToPutBackCommand.ExecuteAsync(row);
        Assert.False(putBack.AskToPutBackCommand.CanExecute(row));
        await asking;

        var agreed = putBack.ConfirmCommand.ExecuteAsync(null);
        Assert.False(putBack.ConfirmCommand.CanExecute(null));
        await agreed;
        await putBack.ConfirmCommand.ExecuteAsync(null); // The sheet has gone, so there is nothing left to agree to.
        Settle(window);

        Assert.Single(viewModel.Saves.History.Changes);
        Assert.Equal(2, viewModel.Saves.Backups.Count);
    }

    [AvaloniaFact]
    public async Task SavesThatAreTheSameAlready_SaySo_WithOnlyClose()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await AskAsync(window, viewModel);
        await AgreeAsync(window, viewModel);

        await AskAsync(window, viewModel);

        Assert.Equal("These saves are already in your game.", viewModel.Saves.PutBack.Question!.Lines[0]); // AskAsync waited for it.
        Assert.False(Named<Button>(window, "ConfirmPutBackButton").IsEffectivelyVisible);
        Assert.Equal("Close", Shown<Button>(window, "CancelPutBackButton").Content);
        await PressAsync(window, "CancelPutBackButton");
        Assert.Empty(viewModel.Saves.PutBack.StatusMessage);
    }

    [AvaloniaFact]
    public async Task WithTheGameOpen_TheSheetStays_SaysToCloseIt_AndWorksOnceItIs()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await AskAsync(window, viewModel);
        _host.Game.ClosedFor = 0;

        await AgreeAsync(window, viewModel);

        Assert.Contains("Close it, then try again.", Shown<TextBlock>(window, "PutBackSheetError").Text, StringComparison.Ordinal);
        Assert.Equal(Before, _scenario.Saves);
        Assert.Single(viewModel.Saves.Backups);
        Screenshots.Save(window, "saves-put-back-game-open");

        _host.Game.ClosedFor = null;
        await PressAsync(window, "ConfirmPutBackButton", () => !viewModel.Saves.PutBack.IsBusy && !viewModel.Saves.PutBack.IsError);
        Assert.Equal(After, _scenario.Saves);
    }

    [AvaloniaFact]
    public async Task SavesPlayedSinceTheSheetOpened_ShowAFreshPreview_AndNothingIsWritten()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await AskAsync(window, viewModel);
        _scenario.Save("Slot_2", "made meanwhile");
        var now = _scenario.Saves;

        await AgreeAsync(window, viewModel);

        Assert.True(Shown<TextBlock>(window, "PutBackSheetError").IsEffectivelyVisible);
        Assert.Contains("2 saves in Slot 1 and Slot 2 are replaced.", viewModel.Saves.PutBack.Question!.Lines); // The sheet stays.
        Assert.Equal(now, _scenario.Saves);
    }

    [AvaloniaFact]
    public async Task ABackupThatCantBeTrusted_IsRefusedOnThePage_WithNoSheet()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        _host.FileSystem.File.WriteAllText(viewModel.Saves.Backups[0].Backup.Path, "not a zip");

        await PressAsync(window, RowButtons(window, "PutBack")[0], () => viewModel.Saves.PutBack is { IsError: true, IsBusy: false });

        Assert.Null(viewModel.Saves.PutBack.Question);
        Assert.True(Shown<TextBlock>(window, "PutBackStatus").IsEffectivelyVisible);
        Assert.Equal(Before, _scenario.Saves);
    }

    [AvaloniaFact]
    public async Task WhileABackupIsBeingMade_ThePreviewWaitsForIt()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var saves = viewModel.Saves;
        using var gate = new ManualResetEventSlim();
        var listings = 0;
        _host.FileSystem.BeforeListing = _ =>
        {
            // Only the backup's own read is slow: a preview that didn't wait would be done at once.
            if (Interlocked.Increment(ref listings) == 1)
            {
                gate.Wait(TimeSpan.FromSeconds(10));
            }
        };
        var backingUp = saves.BackUpCommand.ExecuteAsync(null);
        await UntilAsync(() => Volatile.Read(ref listings) >= 1);

        var asking = saves.PutBack.AskToPutBackCommand.ExecuteAsync(saves.Backups[0]);
        await Task.WhenAny(asking, Task.Delay(1000, TestContext.Current.CancellationToken));
        Assert.False(backingUp.IsCompleted);
        Assert.Null(saves.PutBack.Question);

        gate.Set();
        await Task.WhenAll(backingUp, asking);
        Settle(window);
        Assert.NotNull(saves.PutBack.Question);
        Assert.Equal(2, saves.Backups.Count);
    }

    [AvaloniaFact]
    public async Task ChoosingAnotherProfile_ClosesTheSheet()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await AskAsync(window, viewModel);

        await viewModel.Saves.LoadAsync(null, TestContext.Current.CancellationToken);
        await viewModel.Saves.PutBack.ConfirmCommand.ExecuteAsync(null);

        Assert.Null(viewModel.Saves.PutBack.Question);
        Assert.Equal(Before, _scenario.Saves);
    }

    [AvaloniaFact]
    public async Task ChoosingAnotherProfile_WhileThePreviewIsWorkedOut_ShowsNoSheet()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var saves = viewModel.Saves;
        using var gate = new ManualResetEventSlim();
        var listings = 0;
        _host.FileSystem.BeforeListing = _ =>
        {
            Interlocked.Increment(ref listings);
            gate.Wait(TimeSpan.FromSeconds(10));
        };
        var asking = saves.PutBack.AskToPutBackCommand.ExecuteAsync(saves.Backups[0]);
        await UntilAsync(() => Volatile.Read(ref listings) >= 1);

        await saves.LoadAsync(null, TestContext.Current.CancellationToken);
        gate.Set();
        await asking;
        Settle(window);

        Assert.Null(saves.PutBack.Question);
    }

    [AvaloniaFact]
    public async Task WithManyCharactersAndSaves_TheButtonsStayInSight_AndTheRestScrolls()
    {
        var (window, viewModel) = await _scenario.OpenAsync(alsoPlayed: ["Brosca", "Cousland", "Lyra", "Mahariel", "Surana"]);
        await AskAsync(window, viewModel);
        Screenshots.Save(window, "saves-put-back-many-saves");

        viewModel.Saves.PutBack.ShowDetails = true;
        Settle(window);

        Assert.True(viewModel.Saves.PutBack.Question!.Details.Count > 100); // AskAsync waited for it.
        AssertInTheWindow(window, "ConfirmPutBackButton", "CancelPutBackButton");
        Screenshots.Save(window, "saves-put-back-many-saves-details");
    }

    [AvaloniaFact]
    public async Task InEveryLook_AndAtTheSmallestWindow_TheSheetReads()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await AskAsync(window, viewModel);
        var themes = ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.
        try
        {
            foreach (var look in AppThemes.All)
            {
                themes.Apply(look);
                Settle(window);
                Assert.True(Shown<Button>(window, "ConfirmPutBackButton").IsEffectivelyVisible, look.Id);
                Screenshots.Save(window, $"saves-put-back-{look.Id}");
            }
        }
        finally
        {
            themes.Apply(AppThemes.Default);
        }

        (window.Width, window.Height) = (720, 480); // The window's least size.
        viewModel.Saves.PutBack.ShowDetails = true;
        Settle(window);
        AssertInTheWindow(window, "ConfirmPutBackButton", "CancelPutBackButton");
        Screenshots.Save(window, "saves-put-back-smallest-window");
    }

    private static void AssertInTheWindow(Window window, params string[] buttons)
    {
        foreach (var name in buttons)
        {
            var button = Shown<Button>(window, name);
            Assert.True(new Rect(window.ClientSize).Contains(new Rect(button.TranslatePoint(default, window)!.Value, button.Bounds.Size)), name); // It's in the window.
        }
    }
}
