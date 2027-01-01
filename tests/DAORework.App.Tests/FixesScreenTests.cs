using System.IO.Abstractions.TestingHelpers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Application.Profiles;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>The Fixes tab (P2.5-06): the 4 GB patch and DXVK applied and removed through a plan, and a fix Steam undid.</summary>
public sealed class FixesScreenTests : IDisposable
{
    private const int FixesTab = MainWindowViewModel.FixesPage;
    private static readonly string _release = MockUnixSupport.Path(@"C:\Users\Me\Downloads\dxvk-2.3.zip");

    private readonly AppTestHost _host = new();
    private readonly byte[] _original = FixFixtures.Executable();

    private static string Exe => GamePaths.GameExecutable(AppTestHost.InstallDirectory);

    private static string D3D9 => Path.Combine(AppTestHost.InstallDirectory, "bin_ship", "d3d9.dll");

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task LargeAddressAware_ShowsThePlan_ThenApplies_AndShowsWhenSteamUndidIt()
    {
        var (window, viewModel) = await OpenFixesTabAsync();
        var change = viewModel.Fixes.Change;

        await change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);

        Assert.False(change.IsError, change.StatusMessage);
        Assert.Equal("Turn on the 4 GB patch", change.PlanTitle);
        window.UpdateLayout();
        Assert.True(Visible(window, "FixPlanCard"));
        Assert.Contains("Lets the game use up to 4 GB of memory.", change.Lines);
        Assert.Contains("  Replace bin_ship/daorigins.exe", change.PlanLines);
        Assert.True(change.ApplyCommand.CanExecute(null));
        Assert.Equal(_original, _host.FileSystem.File.ReadAllBytes(Exe));
        Screenshots.Save(window, "18-fixes-plan");

        await change.ApplyCommand.ExecuteAsync(null);

        Assert.False(change.IsError, change.StatusMessage);
        Assert.StartsWith("Done.", change.StatusMessage, StringComparison.Ordinal);
        window.UpdateLayout();
        Assert.False(Visible(window, "FixPlanCard"));
        Assert.True(FixFixtures.LargeAddressAware(_host.FileSystem.File.ReadAllBytes(Exe)));
        var applied = Assert.Single(viewModel.Fixes.Status.Applied);
        Assert.True(applied.InEffect);
        Assert.StartsWith("4 GB patch", applied.Title, StringComparison.Ordinal);
        window.UpdateLayout();
        Assert.True(Visible(window, "RemoveLaaButton"));
        Assert.False(Visible(window, "ApplyLaaButton"));

        // Read again after the change: the flag is DAORework's, so it's the switch, not another tool's.
        await viewModel.Fixes.Reading;
        Assert.True(viewModel.Fixes.Switches.FlagSet);
        Assert.False(viewModel.Fixes.Switches.SetElsewhere);

        // What Steam's Verify integrity does: it puts the original executable back.
        _host.FileSystem.File.WriteAllBytes(Exe, _original);
        await viewModel.Fixes.Status.RefreshAsync(TestContext.Current.CancellationToken);
        await viewModel.Fixes.Reading;
        window.UpdateLayout();

        var undone = Assert.Single(viewModel.Fixes.Status.Applied);
        Assert.False(undone.InEffect);
        Assert.True(Visible(window, "ApplyLaaButton"));
        Assert.Contains("A game update or Steam's Verify integrity can do that.", Text(window, "LaaPutBack"), StringComparison.Ordinal);
        Screenshots.Save(window, "19-fixes-undone");
    }

    [AvaloniaFact]
    public async Task Dxvk_SetUpFromAChosenFile_ThenTurnedOff()
    {
        _host.FileSystem.AddFile(_release, new MockFileData(FixFixtures.DxvkRelease("2.3")));
        var (window, viewModel) = await OpenFixesTabAsync();
        var change = viewModel.Fixes.Change;

        change.InstallDxvkCommand.Execute(null);
        window.UpdateLayout();

        Assert.Equal("Set up DXVK", change.PlanTitle);
        Assert.True(Visible(window, "DxvkSteps"));
        Assert.False(change.ApplyCommand.CanExecute(null));
        Assert.Empty(_host.Picker.Titles);

        _host.Picker.Enqueue(_release);
        await change.Setup.ChooseCommand.ExecuteAsync(null);

        Assert.False(change.Setup.IsError, change.Setup.StatusMessage);
        Assert.Equal("Choose the DXVK file you downloaded", Assert.Single(_host.Picker.Titles));
        Assert.Equal("dxvk-2.3.zip", change.Setup.Chosen);
        Assert.Equal("Set up DXVK", change.PlanTitle);
        Assert.True(change.ApplyCommand.CanExecute(null));
        Assert.False(_host.FileSystem.File.Exists(D3D9));
        window.UpdateLayout();
        Assert.Equal("dxvk-2.3.zip is ready.", Text(window, "DxvkChosen"));
        Screenshots.Save(window, "18-fixes-dxvk");

        await change.ApplyCommand.ExecuteAsync(null);

        Assert.False(change.IsError, change.StatusMessage);
        Assert.True(_host.FileSystem.File.Exists(D3D9));
        Assert.Equal("DXVK 2.3", Assert.Single(viewModel.Fixes.Status.Applied).Title);
        window.UpdateLayout();
        Assert.True(Visible(window, "RemoveDxvkButton"));
        Assert.False(Visible(window, "InstallDxvkButton"));

        await change.RemoveDxvkCommand.ExecuteAsync(null);
        Assert.Equal("Turn off DXVK", change.PlanTitle);
        window.UpdateLayout();
        Assert.True(Visible(window, "FixPlanCard"));
        Assert.False(Visible(window, "DxvkSteps"));
        await change.ApplyCommand.ExecuteAsync(null);

        Assert.False(change.IsError, change.StatusMessage);
        Assert.False(_host.FileSystem.File.Exists(D3D9));
        Assert.Empty(viewModel.Fixes.Status.Applied);
        window.UpdateLayout();
        Assert.True(Visible(window, "InstallDxvkButton"));
    }

    [AvaloniaFact]
    public async Task RollBack_AFixChange_AskedOnceMore_ThenPutsTheOriginalBack()
    {
        var (window, viewModel) = await OpenFixesTabAsync();
        await viewModel.Fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);
        await viewModel.Fixes.Change.ApplyCommand.ExecuteAsync(null);
        var status = viewModel.Fixes.Status;
        var backup = Assert.Single(status.Backups);
        Assert.Equal("Before it: no fixes", backup.Before);
        Assert.Equal("Turned on 4 GB patch", backup.Change);

        await status.RollBackToCommand.ExecuteAsync(backup);

        Assert.StartsWith("Undo back to before \u201cTurned on 4 GB patch\u201d? ", status.Question?.Text, StringComparison.Ordinal);
        Assert.EndsWith("the fixes that were on before it are on again.", status.Question?.Text, StringComparison.Ordinal);
        Assert.True(FixFixtures.LargeAddressAware(_host.FileSystem.File.ReadAllBytes(Exe)));
        Screenshots.Save(window, "20-fixes-rollback");

        await status.ConfirmRollbackCommand.ExecuteAsync(null);

        Assert.False(status.IsError, status.StatusMessage);
        Assert.StartsWith("Undone: 1 file put back", status.StatusMessage, StringComparison.Ordinal);
        Assert.Equal(_original, _host.FileSystem.File.ReadAllBytes(Exe));
        Assert.Empty(status.Applied);
    }

    /// <summary>The check reads the game's program, which looked as if the game had it open (P2.10-02).</summary>
    [AvaloniaFact]
    public async Task AFixAndAChange_AskedWhileTheGameIsChecked_WaitForTheCheck()
    {
        var (_, viewModel) = await OpenFixesTabAsync();
        await viewModel.CheckingGame;
        var reading = new TaskCompletionSource();
        viewModel.Diagnostics.BeforeWorkAsync = () => reading.Task;
        var check = viewModel.Diagnostics.RunDiagnosticsCommand.ExecuteAsync(null);

        var preview = viewModel.Fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);
        var change = viewModel.Change.RunAsync("A change", _ => Task.FromResult(check.IsCompleted));
        await Task.WhenAny(preview, change, Task.Delay(500, TestContext.Current.CancellationToken));

        Assert.False(preview.IsCompleted);
        Assert.False(change.IsCompleted);

        reading.SetResult();
        await preview;

        Assert.True(await change);
        Assert.True(viewModel.Fixes.Change.CanApply);
    }

    [AvaloniaFact]
    public async Task RollBack_Cancelled_KeepsTheFix()
    {
        var (_, viewModel) = await OpenFixesTabAsync();
        await viewModel.Fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);
        await viewModel.Fixes.Change.ApplyCommand.ExecuteAsync(null);
        var status = viewModel.Fixes.Status;
        await status.RollBackToCommand.ExecuteAsync(status.Backups[0]);

        status.CancelRollbackCommand.Execute(null);
        await status.ConfirmRollbackCommand.ExecuteAsync(null);

        Assert.Equal("Nothing was changed.", status.StatusMessage);
        Assert.True(FixFixtures.LargeAddressAware(_host.FileSystem.File.ReadAllBytes(Exe)));
        Assert.Single(status.Applied);
    }

    [AvaloniaFact]
    public async Task Dxvk_PickerCancelled_KeepsTheSheet_AndCancelChangesNothing()
    {
        var (_, viewModel) = await OpenFixesTabAsync();
        var change = viewModel.Fixes.Change;
        change.InstallDxvkCommand.Execute(null);

        await change.Setup.ChooseCommand.ExecuteAsync(null);

        Assert.True(change.IsOpen);
        Assert.Null(change.Setup.Chosen);
        Assert.False(change.ApplyCommand.CanExecute(null));

        change.CancelPlanCommand.Execute(null);

        Assert.False(change.IsOpen);
        Assert.False(change.Setup.IsShown);
        Assert.Equal("Nothing was changed.", change.StatusMessage);
    }

    [AvaloniaFact]
    public async Task Apply_ProfileWithoutAnInstallFolder_SaysWhereToChooseOne()
    {
        var (_, viewModel) = await OpenFixesTabAsync();
        await viewModel.Fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);
        Assert.True(viewModel.Fixes.Change.IsOpen); // Asked again from Home's step, say, with a preview up.
        var profiles = _host.Resolve<IProfileRepository>();
        var profile = await profiles.LoadAsync("Default", TestContext.Current.CancellationToken);
        await profiles.SaveAsync(profile! with { InstallDirectory = null }, TestContext.Current.CancellationToken);

        await viewModel.Fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);

        Assert.True(viewModel.Fixes.Change.IsError);
        Assert.False(viewModel.Fixes.Change.IsOpen);
        Assert.Contains("Choose it on the Profile page", viewModel.Fixes.Change.StatusMessage, StringComparison.Ordinal);
        Assert.EndsWith($"({DiagnosticCodes.FixInstallNotSet})", viewModel.Fixes.Change.StatusMessage, StringComparison.Ordinal);
    }

    internal static bool Visible(Window window, string name) => HomeScenario.Find<Control>(window, name).IsEffectivelyVisible;

    internal static string? Text(Window window, string name) => HomeScenario.Find<TextBlock>(window, name).Text;

    /// <summary>Opens the window on Fixes, with <paramref name="program"/> as the game's program.</summary>
    internal static async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenFixesTabAsync(AppTestHost host, byte[] program)
    {
        ArgumentNullException.ThrowIfNull(host);
        host.SeedRealisticInstall();
        host.FileSystem.AddFile(Exe, new MockFileData(program));
        var viewModel = host.Resolve<MainWindowViewModel>();
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.Profiles.NewProfileName = "Default";
        await viewModel.Profiles.CreateProfileCommand.ExecuteAsync(null);
        await viewModel.SelectProfileAsync("Default", TestContext.Current.CancellationToken);
        var tabs = window.FindControl<TabControl>("Pages") ?? throw new InvalidOperationException("No tab control named Pages.");
        tabs.SelectedIndex = FixesTab;
        window.UpdateLayout();
        return (window, viewModel);
    }

    private Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenFixesTabAsync() => OpenFixesTabAsync(_host, _original);
}
