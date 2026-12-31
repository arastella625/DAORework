using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using DAORework.App.Controls;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using Xunit;
using static DAORework.App.Tests.ArrangeScenario;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>Saves (M5): how many saves aren't backed up, <i>Back up now</i>, and the backups, or the blank ledger.</summary>
public sealed class SavesScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public SavesScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task NoBackupsYet_ShowsTheLedger_ThenBackUpNow_SaysTheyreBackedUp()
    {
        var (window, viewModel) = await OpenOnSavesAsync();

        Assert.True(Shown<Control>(window, "NoBackupsYet").IsEffectivelyVisible);
        Assert.NotNull(Shown<TintedMask>(window, "NoBackupsYetPicture").Source);
        Assert.False(Named<Control>(window, "SavesStateCard").IsEffectivelyVisible);
        Assert.False(Named<Control>(window, "BackupsCard").IsEffectivelyVisible);
        Screenshots.Save(window, "saves-none-yet");

        await viewModel.Saves.BackUpCommand.ExecuteAsync(null);
        Settle(window);

        Assert.False(Named<Control>(window, "NoBackupsYet").IsEffectivelyVisible);
        Assert.Equal("Your saves are backed up", Shown<TextBlock>(window, "SavesHeadline").Text);
        Assert.Equal("Your one save, just now.", Shown<TextBlock>(window, "SavesWords").Text);
        Assert.StartsWith("1 save · ", Assert.Single(viewModel.Saves.Backups).Says, StringComparison.Ordinal);
        Assert.True(Shown<Control>(window, "BackupsCard").IsEffectivelyVisible);
        Screenshots.Save(window, "saves-backed-up");
    }

    [AvaloniaFact]
    public async Task WhileBackingUp_TheBandRuns_InPlaceOfTheButton()
    {
        var (window, viewModel) = await OpenOnSavesAsync();
        var seen = new List<string>();
        void Watch(object? sender, PropertyChangedEventArgs e)
        {
            // The last thing said when a backup starts, so the card has heard it should show.
            if (e.PropertyName == nameof(SavesPageViewModel.NoBackupsYet) && viewModel.Saves.IsBackingUp)
            {
                Settle(window);
                seen.Add($"{viewModel.Saves.Headline} | {Named<ProgressBar>(window, "BackingUpProgress").IsEffectivelyVisible} | {Named<Button>(window, "BackUpButton").IsVisible}");
                Screenshots.Save(window, "saves-backing-up");
            }
        }

        viewModel.Saves.PropertyChanged += Watch;
        await viewModel.Saves.BackUpCommand.ExecuteAsync(null);
        viewModel.Saves.PropertyChanged -= Watch;

        Assert.Equal(["Backing up your saves | True | False"], seen);
        Assert.False(viewModel.Saves.IsBackingUp);
    }

    [AvaloniaFact]
    public async Task APlayAfterTheBackup_IsCounted_WhenTheTabIsShownAgain()
    {
        var (window, viewModel) = await OpenOnSavesAsync();
        await viewModel.Saves.BackUpCommand.ExecuteAsync(null);
        var save = _host.FileSystem.AllFiles.Single(f => f.EndsWith("Slot_1.das", StringComparison.Ordinal));
        _host.FileSystem.File.SetLastWriteTimeUtc(save, DateTime.UtcNow.AddMinutes(5)); // Saved again, after the backup.

        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        Settle(window);
        viewModel.SelectedPage = MainWindowViewModel.SavesPage;
        await UntilAsync(window, () => viewModel.Saves.Headline == "1 save isn't backed up");

        Assert.Equal("You've played since your newest backup.", Shown<TextBlock>(window, "SavesWords").Text);
        Screenshots.Save(window, "saves-not-backed-up");
    }

    [AvaloniaFact]
    public async Task KeepTheNewest_OffersTheMocksChoices_AndOpenFolder_ShowsTheBackups()
    {
        var (window, viewModel) = await OpenOnSavesAsync();
        await viewModel.Saves.BackUpCommand.ExecuteAsync(null);
        Settle(window);
        var keep = Shown<ComboBox>(window, "KeepLatest");

        Assert.Equal([5, 10, 25, 100], keep.Items.Cast<int>());
        Assert.Equal(10, keep.SelectedItem);
        keep.SelectedItem = 25;
        Assert.Equal(25, viewModel.Saves.Keep.Latest);
        await viewModel.Saves.Keep.Saving;
        var again = _host.Resolve<MainWindowViewModel>();
        await again.InitializeAsync(TestContext.Current.CancellationToken);
        Assert.Equal(25, again.Saves.Keep.Latest); // As after a restart.

        Assert.Same(viewModel.Saves.OpenFolderCommand, Shown<Button>(window, "OpenBackupsFolderButton").Command);
        await viewModel.Saves.OpenFolderCommand.ExecuteAsync(null);
        var opened = _host.UriLauncher.LastUri!;
        Assert.True(opened.IsFile);
        Assert.Equal(Path.GetDirectoryName(viewModel.Saves.Backups[0].Backup.Path) + Path.DirectorySeparatorChar, opened.LocalPath);
        Assert.False(viewModel.Saves.IsError);
    }

    [AvaloniaFact]
    public async Task InEveryLook_TheBackupsRead()
    {
        var (window, viewModel) = await OpenOnSavesAsync();
        await viewModel.Saves.BackUpCommand.ExecuteAsync(null);
        var themes = ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.
        try
        {
            foreach (var look in AppThemes.All)
            {
                themes.Apply(look);
                Settle(window);
                Assert.True(Shown<Control>(window, "BackupsCard").IsEffectivelyVisible, look.Id);
                Screenshots.Save(window, $"saves-{look.Id}");
            }
        }
        finally
        {
            themes.Apply(AppThemes.Default);
        }
    }

    [AvaloniaFact]
    public async Task AtTheSmallestWindow_BackUpNowCanBeReached()
    {
        var (window, viewModel) = await OpenOnSavesAsync();
        await viewModel.Saves.BackUpCommand.ExecuteAsync(null);
        (window.Width, window.Height) = (720, 480); // The window's least size.
        Settle(window);

        var button = Shown<Button>(window, "BackUpButton");
        Assert.True(new Rect(window.ClientSize).Contains(new Rect(button.TranslatePoint(default, window)!.Value, button.Bounds.Size)));
        Screenshots.Save(window, "saves-smallest-window");
    }

    [AvaloniaFact]
    public async Task SavesThatCantBeCounted_StillListTheBackups_AndSaySo()
    {
        var (window, viewModel) = await OpenOnSavesAsync();
        await viewModel.Saves.BackUpCommand.ExecuteAsync(null);
        _host.FileSystem.BeforeListing = path =>
        {
            if (path.Contains("Characters", StringComparison.Ordinal))
            {
                throw new UnauthorizedAccessException("Access to the path is denied.");
            }
        };

        await viewModel.Saves.RefreshCommand.ExecuteAsync(null);
        Settle(window);

        Assert.Single(viewModel.Saves.Backups);
        Assert.True(Shown<Control>(window, "BackupsCard").IsEffectivelyVisible);
        Assert.False(Named<Control>(window, "SavesStateCard").IsEffectivelyVisible);
        Assert.False(Named<Control>(window, "NoBackupsYet").IsEffectivelyVisible);
        Assert.StartsWith("Your saves couldn't all be read", viewModel.Saves.StatusMessage, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public async Task AReadStartedBeforeABackup_ThatEndsAfterIt_DoesntBringTheLedgerBack()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var saves = viewModel.Saves;
        using var gate = new ManualResetEventSlim();
        var counts = 0;
        _host.FileSystem.BeforeListing = path =>
        {
            // The first read of the saves waits, as on a slow disk, until the backup is made.
            if (path.Contains("Characters", StringComparison.Ordinal) && Interlocked.Increment(ref counts) == 1)
            {
                gate.Wait(TimeSpan.FromSeconds(10));
            }
        };

        var stale = saves.RefreshCommand.ExecuteAsync(null); // Lists no backups, then waits at the saves.
        await UntilAsync(window, () => Volatile.Read(ref counts) >= 1);
        await saves.BackUpCommand.ExecuteAsync(null);
        gate.Set();
        await stale;
        Settle(window);

        Assert.False(saves.NoBackupsYet);
        Assert.Single(saves.Backups);
        Assert.Equal("Your one save, just now.", saves.Words);
    }

    private static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    // The tab reads the saves again in the background when it's shown.
    private static async Task UntilAsync(Window window, Func<bool> done)
    {
        for (var i = 0; i < 100 && !done(); i++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
            Settle(window);
        }

        Assert.True(done());
    }

    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenOnSavesAsync()
    {
        var opened = await _scenario.OpenAsync();
        opened.ViewModel.SelectedPage = MainWindowViewModel.SavesPage;
        await opened.ViewModel.Saves.RefreshCommand.ExecuteAsync(null);
        Settle(opened.Window);
        return opened;
    }
}
