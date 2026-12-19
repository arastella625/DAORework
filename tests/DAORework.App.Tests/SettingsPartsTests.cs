using System.IO.Abstractions.TestingHelpers;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using Xunit;
using static DAORework.App.Tests.ArrangeScenario;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>Settings' parts in the small ways M7 settled: each opens at its top, and says plainly what it can't do.</summary>
public sealed class SettingsPartsTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public SettingsPartsTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    public void Dispose()
    {
        ((App)Avalonia.Application.Current!).Themes.Apply(AppThemes.Default); // The headless host runs App.
        _host.Dispose();
    }

    [AvaloniaFact]
    public async Task EachPart_OpensAtItsTop()
    {
        var (window, _) = await OpenOnSettingsAsync(SettingsPart.Look);
        window.Width = 720;
        window.Height = 480;
        Settle(window);
        var shown = Named<ScrollViewer>(window, "SettingsShown");
        shown.Offset = new Vector(0, 120);
        Settle(window);
        Assert.Equal(120, shown.Offset.Y); // The look part is taller than the window.

        Shown<ListBox>(window, "SettingsRail").SelectedIndex = (int)SettingsPart.GameFolders;
        Settle(window);

        Assert.True(shown.Extent.Height - shown.Viewport.Height >= 120); // It could have stayed where it was.
        Assert.Equal(0, shown.Offset.Y);
    }

    [AvaloniaFact]
    public async Task CopyDetails_WithNoProfile_SaysToChooseOne_AndCopiesNothing()
    {
        var (_, viewModel) = await OpenOnSettingsAsync(SettingsPart.Troubleshooting);
        var help = viewModel.Settings.Help;

        await help.CopyCommand.ExecuteAsync(_host.Resolve<DiagnosticsPageViewModel>()); // A check no profile was chosen for.

        Assert.True(help.IsError);
        Assert.Contains("Choose a profile first", help.StatusMessage, StringComparison.Ordinal);
        Assert.Null(_host.Clipboard.Text);
    }

    [AvaloniaFact]
    public async Task CopyDetails_BeforeACheck_SaysNoneHasRun()
    {
        var (_, viewModel) = await OpenOnSettingsAsync(SettingsPart.Troubleshooting);
        viewModel.Diagnostics.Load(viewModel.Diagnostics.ProfileName); // As a profile is when it's chosen: not checked yet.

        await viewModel.Settings.Help.CopyCommand.ExecuteAsync(viewModel.Diagnostics);

        Assert.Contains("The last check: not run yet.", _host.Clipboard.Text, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public async Task SavingTheBugReportFile_DoesntSayTheGameIsBeingChecked()
    {
        var (window, viewModel) = await OpenOnSettingsAsync(SettingsPart.Troubleshooting);
        await viewModel.Diagnostics.RunDiagnosticsCommand.ExecuteAsync(null);
        Settle(window);

        var saving = viewModel.Diagnostics.ExportSupportBundleCommand.ExecuteAsync(null); // Still being written below.
        window.UpdateLayout();

        Assert.True(viewModel.Diagnostics.IsBusy);
        Assert.False(Named<ProgressBar>(window, "CheckingProgress").IsVisible);
        Assert.True(Shown<TextBlock>(window, "CheckHeadline").IsEffectivelyVisible);
        Assert.True(Shown<ItemsControl>(window, "FineChecks").IsEffectivelyVisible);
        await saving;
    }

    [AvaloniaFact]
    public async Task NewDownloads_SaysWhichFolder_InWords()
    {
        var (window, viewModel) = await OpenOnSettingsAsync(SettingsPart.NewDownloads);
        var settings = viewModel.ModsTab.NewDownloads.Settings;
        Assert.Equal("Your Downloads folder", Shown<TextBlock>(window, "DownloadsFolder").Text);

        var mine = MockUnixSupport.Path(@"F:\Mine");
        _host.FileSystem.AddDirectory(mine);
        _host.Picker.Enqueue(mine);
        await settings.ChooseFolderCommand.ExecuteAsync(null);
        Settle(window);

        Assert.Equal("A folder you chose", Shown<TextBlock>(window, "DownloadsFolder").Text);
        Assert.Equal(settings.FolderText, ToolTip.GetTip(Shown<TextBlock>(window, "DownloadsFolder")));
    }

    private static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenOnSettingsAsync(SettingsPart part)
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        viewModel.SelectedPage = MainWindowViewModel.SettingsPage;
        viewModel.Settings.Part = part;
        Settle(window);
        return (window, viewModel);
    }
}
