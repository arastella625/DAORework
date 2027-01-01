using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using Xunit;
using static DAORework.App.Tests.ArrangeScenario;
using static DAORework.App.Tests.HomeScenario;
using static DAORework.App.Tests.SavesPutBackScenario;

namespace DAORework.App.Tests;

/// <summary>A put-back that stopped, once something it needs to settle has gone (ADR-0068, amended): Saves says so, and always has a way on.</summary>
public sealed class SavesStuckScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly SavesPutBackScenario _scenario;

    public SavesStuckScreenTests()
    {
        _scenario = new SavesPutBackScenario(_host);
        FriendlyTimeConverter.Clock = TimeProvider.System; // As the app does when it starts.
    }

    private string Note => _host.FileSystem.AllFiles.Single(path => path.EndsWith("put-back.json", StringComparison.Ordinal));

    public void Dispose()
    {
        FriendlyTimeConverter.Clock = null;
        _host.Dispose();
    }

    [AvaloniaFact]
    public async Task WhenItCantTellHowFarItGot_OneButtonKeepsTheSaves_AsksFirst_AndSavesWorksAgain()
    {
        var (window, viewModel) = await StoppedAsync();
        _host.FileSystem.File.WriteAllText(Note, string.Empty);
        await ReadAgainAsync(window, viewModel);
        var stopped = _scenario.Saves;

        Assert.True(Shown<Control>(window, "PutBackStuck").IsEffectivelyVisible);
        Assert.False(Named<Control>(window, "PutBackUnfinished").IsEffectivelyVisible);
        Assert.False(Named<Control>(window, "SavesStateCard").IsEffectivelyVisible);
        Assert.Contains("can't tell how far it got", Shown<TextBlock>(window, "PutBackStuckWords").Text, StringComparison.Ordinal);
        Assert.StartsWith("The saves you had before are in your backup from Today, ", Shown<TextBlock>(window, "PutBackStuckBackup").Text, StringComparison.Ordinal);
        Screenshots.Save(window, "saves-put-back-stuck");

        await PressAsync(window, "KeepSavesButton", () => viewModel.Saves.PutBack.Question is not null);
        Settle(window);
        Assert.True(viewModel.Saves.History.IsUnfinished);
        Screenshots.Save(window, "saves-put-back-keep-sheet");
        await AgreeAsync(window, viewModel);

        Assert.Equal(stopped, _scenario.Saves);
        Assert.Equal("Your saves stay as they are. You can back them up, and put any backup back.", viewModel.Saves.PutBack.StatusMessage);
        Assert.False(Named<Control>(window, "PutBackStuck").IsEffectivelyVisible);
        Assert.True(Shown<Control>(window, "SavesStateCard").IsEffectivelyVisible);
        Assert.All(RowButtons(window, "PutBack"), row => Assert.True(row.IsEffectivelyEnabled));
    }

    [AvaloniaFact]
    public async Task WhenTheSavesFolderIsAnotherNow_ItSaysSo_WithTheFolderUnderDetails()
    {
        var (window, viewModel) = await StoppedAsync();
        _host.FileSystem.File.WriteAllText(Note, _host.FileSystem.File.ReadAllText(Note).Replace("Characters", "Elsewhere", StringComparison.Ordinal));
        await ReadAgainAsync(window, viewModel);

        Assert.StartsWith("It was in another folder", Shown<TextBlock>(window, "PutBackStuckWords").Text, StringComparison.Ordinal);
        await PressAsync(window, "KeepSavesButton", () => viewModel.Saves.PutBack.Question is not null);
        Assert.Contains(viewModel.Saves.PutBack.Question!.Details, line => line.StartsWith("It was writing: ", StringComparison.Ordinal) && line.EndsWith("Elsewhere", StringComparison.Ordinal)); // Just waited for.
    }

    [AvaloniaFact]
    public async Task WithTheBackupTakenFirstGone_ItNoLongerSaysNothingIsLost_AndASaveInNoBackupStays()
    {
        var (window, viewModel) = await StoppedAsync();
        Assert.StartsWith("Nothing is lost", viewModel.Saves.History.SettleWords, StringComparison.Ordinal);
        _host.FileSystem.File.Delete(viewModel.Saves.Backups.Single(row => row.IsBeforePutBack).Backup.Path);
        await ReadAgainAsync(window, viewModel);
        Assert.StartsWith("One of the two backups is gone.", viewModel.Saves.History.SettleWords, StringComparison.Ordinal);

        await PressAsync(window, "FinishPutBackButton", () => viewModel.Saves.PutBack.Question is not null);
        Settle(window);
        await AgreeAsync(window, viewModel);

        Assert.Equal("The rest of your saves are back. 1 save in no backup was left as it is.", viewModel.Saves.PutBack.StatusMessage);
        Assert.Equal(New, _scenario.Saves["Slot_1"]);
    }

    [AvaloniaFact]
    public async Task WithEveryBackupGone_ItDoesntOfferTheFirstBackup_WhichWouldBeRefused()
    {
        var (window, viewModel) = await StoppedAsync();
        foreach (var row in viewModel.Saves.Backups)
        {
            _host.FileSystem.File.Delete(row.Backup.Path);
        }

        await ReadAgainAsync(window, viewModel);

        Assert.True(viewModel.Saves.NoBackupsYet);
        Assert.False(Named<Control>(window, "NoBackupsYet").IsEffectivelyVisible);
        Assert.True(viewModel.Saves.History.IsUnfinished);
    }

    [AvaloniaFact]
    public async Task ABackupThatLeftAShortcutOut_NamesIt()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var save = _host.FileSystem.AllFiles.First(path => path.EndsWith("Slot_1.das", StringComparison.Ordinal));
        _host.FileSystem.AddFile(Path.Combine(Path.GetDirectoryName(save)!, "guide.url"), new("x")); // A save is in a folder.

        await viewModel.Saves.BackUpCommand.ExecuteAsync(null);
        Settle(window);

        Assert.Equal("Left out guide.url: it's a program or a shortcut, not a save.", viewModel.Saves.StatusMessage);
        Assert.False(viewModel.Saves.IsError);
    }

    private static async Task ReadAgainAsync(Window window, MainWindowViewModel viewModel)
    {
        await viewModel.Saves.RefreshCommand.ExecuteAsync(null);
        Settle(window);
    }

    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> StoppedAsync()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await _scenario.StopAfterAsync(window, viewModel, files: 1);
        return (window, viewModel);
    }
}
