using System.IO.Abstractions.TestingHelpers;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using Xunit;
using static DAORework.App.Tests.FixesScreenTests;

namespace DAORework.App.Tests;

/// <summary>Fixes' two cards as M4 settled them (ADR-0066 §3): the lock on Steam's copy, and DXVK's sheet.</summary>
public sealed class FixCardsScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task OnSteamsCopy_ThePatchHasALock_AndNoSwitch_WhileDxvkIsStillOffered()
    {
        var (window, _) = await OpenFixesTabAsync(_host, FixFixtures.SteamExecutable());
        window.UpdateLayout();

        Assert.True(Visible(window, "LaaLocked"));
        Assert.True(Visible(window, "LaaSteamLine"));
        Assert.False(Visible(window, "ApplyLaaButton"));
        Assert.False(Visible(window, "RemoveLaaButton"));
        Assert.True(Visible(window, "InstallDxvkButton"));
        Screenshots.Save(window, "fixes-steam");
    }

    [AvaloniaFact]
    public async Task InEveryLook_TheLockAndTheSetUpButtonShow()
    {
        var (window, _) = await OpenFixesTabAsync(_host, FixFixtures.SteamExecutable());
        var themes = ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.
        try
        {
            foreach (var look in AppThemes.All)
            {
                themes.Apply(look);
                window.UpdateLayout();

                Assert.True(Visible(window, "LaaLocked"), look.Id);
                Assert.True(Visible(window, "InstallDxvkButton"), look.Id);
                Screenshots.Save(window, $"fixes-steam-{look.Id}");
            }
        }
        finally
        {
            themes.Apply(AppThemes.Default);
        }
    }

    [AvaloniaFact]
    public async Task OnACopyThatCanBePatched_ThereIsNoLock()
    {
        var (window, _) = await OpenFixesTabAsync(_host, FixFixtures.Executable());
        window.UpdateLayout();

        Assert.True(Visible(window, "ApplyLaaButton"));
        Assert.False(Visible(window, "LaaLocked"));
        Assert.False(Visible(window, "LaaSteamLine"));
        Assert.False(Visible(window, "RemoveDxvkButton")); // DXVK is turned on by setting it up.
        Screenshots.Save(window, "fixes");
    }

    [AvaloniaFact]
    public async Task DxvksSheet_OpensItsReleasesPage()
    {
        var (_, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.Executable());
        viewModel.Fixes.Change.InstallDxvkCommand.Execute(null);

        viewModel.Fixes.Change.Setup.OpenPageCommand.Execute(null);

        Assert.Equal(new Uri(DxvkSetupViewModel.ReleasesPage), _host.UriLauncher.LastUri);
        Assert.False(viewModel.Fixes.Change.Setup.IsError);
    }

    [AvaloniaFact]
    public async Task AFileWithNoDxvkInIt_IsRefusedOnTheSheet_WhichStaysUp()
    {
        var notDxvk = MockUnixSupport.Path(@"C:\Users\Me\Downloads\hair.zip");
        _host.FileSystem.AddFile(notDxvk, new MockFileData("not a release"));
        var (window, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.Executable());
        var change = viewModel.Fixes.Change;
        change.InstallDxvkCommand.Execute(null);
        _host.Picker.Enqueue(notDxvk);

        await change.Setup.ChooseCommand.ExecuteAsync(null);
        window.UpdateLayout();

        Assert.True(change.IsOpen);
        Assert.True(change.Setup.IsError);
        Assert.True(Visible(window, "DxvkSetupError"));
        Assert.Null(change.Setup.Chosen); // Refused, so not "ready".
        Assert.False(Visible(window, "DxvkChosen"));
        Assert.False(change.ApplyCommand.CanExecute(null));
        Assert.Equal(string.Empty, change.StatusMessage);
    }

    /// <summary>Another tool's d3d9.dll, such as ReShade's, is never replaced (ADR-0013).</summary>
    [AvaloniaFact]
    public async Task AnotherToolsFile_InTheWay_StopsDxvk_AndSaysWhy()
    {
        var release = MockUnixSupport.Path(@"C:\Users\Me\Downloads\dxvk-2.3.zip");
        _host.FileSystem.AddFile(release, new MockFileData(FixFixtures.DxvkRelease("2.3")));
        var (window, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.Executable());
        _host.FileSystem.AddFile(Path.Combine(AppTestHost.InstallDirectory, "bin_ship", "d3d9.dll"), new MockFileData("another tool's"));
        var change = viewModel.Fixes.Change;
        change.InstallDxvkCommand.Execute(null);
        _host.Picker.Enqueue(release);

        await change.Setup.ChooseCommand.ExecuteAsync(null);
        window.UpdateLayout();

        Assert.Contains("is not a file this fix can replace", Assert.Single(change.Problems), StringComparison.Ordinal);
        Assert.True(Visible(window, "FixPlanProblems"));
        Assert.False(change.ApplyCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public async Task AtTheSmallestWindow_TheSheetsButtonsStillShow()
    {
        var (window, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.Executable());
        (window.Width, window.Height) = (720, 480); // The window's least size.
        await viewModel.Fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);
        viewModel.Fixes.Change.ShowDetails = true;
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        var card = window.GetVisualDescendants().OfType<Control>().First(c => c.Name == "FixPlanCard");
        Assert.True(new Rect(window.ClientSize).Contains(new Rect(card.TranslatePoint(default, window)!.Value, card.Bounds.Size)));
        var body = window.GetVisualDescendants().OfType<ScrollViewer>().First(c => c.Name == "FixPlanBody");
        Assert.True(body.MaxHeight < window.ClientSize.Height); // A longer plan scrolls, under the buttons.
        Screenshots.Save(window, "fixes-plan-smallest-window");
    }
}
