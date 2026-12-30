using System.IO.Abstractions.TestingHelpers;
using Avalonia.Headless.XUnit;
using DAORework.App.ViewModels;
using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Mods.Apply;
using DAORework.Core.Mods.Planning;
using Xunit;
using static DAORework.App.Tests.FixesScreenTests;

namespace DAORework.App.Tests;

/// <summary>
/// Fixes and History after something other than DAORework, or an undo, changed what they show (playtest, 2026-12-24).
/// </summary>
public sealed class ChangedOutsideTests : IDisposable
{
    private static readonly string _release = MockUnixSupport.Path(@"C:\Users\Me\Downloads\dxvk-2.3.zip");

    private readonly AppTestHost _host = new();

    private static string Exe => GamePaths.GameExecutable(AppTestHost.InstallDirectory);

    private static string D3D9 => Path.Combine(AppTestHost.InstallDirectory, "bin_ship", "d3d9.dll");

    public void Dispose() => _host.Dispose();

    /// <summary>It said the patch was off, and that Steam had put the original back.</summary>
    [AvaloniaFact]
    public async Task AnotherProgramWithTheFlag_InPlaceOfTheOnePatched_IsSaidAsOn()
    {
        var (window, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.Executable());
        await TurnOnLaaAsync(viewModel);
        var other = FixFixtures.FlaggedExecutable();
        other[^1] ^= 0xFF;

        _host.FileSystem.File.WriteAllBytes(Exe, other);
        await ReadAgainAsync(viewModel);
        window.UpdateLayout();

        Assert.False(Assert.Single(viewModel.Fixes.Status.Applied).InEffect);
        Assert.True(Visible(window, "LaaSetElsewhere"));
        Assert.True(Visible(window, "LaaElsewhereLine"));
        Assert.False(Visible(window, "LaaPutBack"));
        Assert.False(Visible(window, "ApplyLaaButton"));
        Assert.False(Visible(window, "RemoveLaaButton"));
        Screenshots.Save(window, "fixes-laa-other-program");
    }

    /// <summary>It said Steam did it, and to set DXVK up again, which DAORework refuses over a file it didn't place.</summary>
    [AvaloniaFact]
    public async Task AnotherToolsFile_InDxvksPlace_IsSaid_WithoutBlamingSteam()
    {
        var (window, viewModel) = await OpenWithDxvkAsync();

        _host.FileSystem.File.WriteAllText(D3D9, "Another graphics tool.");
        await ReadAgainAsync(viewModel);
        window.UpdateLayout();

        Assert.Equal("Something other than DAORework put another file in DXVK's place, so DAORework leaves it as it is. To set DXVK up again, first move d3d9.dll out of bin_ship in your game folder.", Text(window, "DxvkPutBack"));
        Assert.False(Visible(window, "RemoveDxvkButton"));
        Assert.False(Visible(window, "InstallDxvkButton")); // It would only be refused.
        Screenshots.Save(window, "fixes-dxvk-replaced");

        _host.FileSystem.File.Delete(D3D9);
        HomeScenario.FromWindows(window, "Activated"); // Back from moving it away.
        await HomeScenario.UntilAsync(() => !viewModel.Fixes.Switches.DxvkIsAnothers);
        window.UpdateLayout();

        Assert.True(Visible(window, "InstallDxvkButton"));
    }

    /// <summary>
    /// Read then, the change's own journal said it had stopped, and Home offered to finish it or put it back. Never read
    /// afterwards, the card went on asking for a file the player had moved away meanwhile.
    /// </summary>
    [AvaloniaTheory]
    [InlineData("a fix")]
    [InlineData("a mod")]
    [InlineData("a mod that runs inside the game")]
    public async Task ComingBack_WhileAChangeRuns_ReadsTheFixesOnlyOnceItEnds(string change)
    {
        var (window, viewModel) = await OpenWithDxvkAsync();
        _host.FileSystem.File.WriteAllText(D3D9, "Another graphics tool.");
        await ReadAgainAsync(viewModel);
        Assert.True(viewModel.Fixes.Switches.DxvkIsAnothers);
        var held = new TaskCompletionSource<bool>();
        viewModel.Fixes.Change.BeforeWorkAsync = () => held.Task;
        viewModel.ModsTab.Programs.BeforeWorkAsync = () => held.Task;
        Task running = change switch
        {
            "a fix" => viewModel.Fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null),
            "a mod" => viewModel.Change.RunAsync("Turning on a mod", _ => held.Task),
            _ => viewModel.ModsTab.Programs.RefreshActiveAsync(TestContext.Current.CancellationToken), // Busy as while it's turned on.
        };
        var reads = 0;
        viewModel.Fixes.Status.PropertyChanged += (_, e) => reads += e.PropertyName == nameof(PageViewModel.IsBusy) && viewModel.Fixes.Status.IsBusy ? 1 : 0;

        HomeScenario.FromWindows(window, "Activated");
        Assert.Equal(0, reads);

        held.SetResult(true);
        await running;
        if (change == "a fix")
        {
            HomeScenario.FromWindows(window, "Activated"); // Only its preview was worked out: once it's in, it reads them itself.
        }

        Assert.Equal(1, reads);
        await HomeScenario.UntilAsync(() => !viewModel.Fixes.Status.IsBusy);
        await viewModel.Fixes.Reading;
    }

    /// <summary>The look put off can start as a change's own read does. Each cleared the list first, then both filled it.</summary>
    [AvaloniaFact]
    public async Task TwoReadsAtOnce_ListAFixOnce()
    {
        var (_, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.Executable());
        await TurnOnLaaAsync(viewModel);
        var status = viewModel.Fixes.Status;

        await Task.WhenAll(status.RefreshAsync(TestContext.Current.CancellationToken), status.RefreshAsync(TestContext.Current.CancellationToken));
        await viewModel.Fixes.Reading;

        Assert.Single(status.Applied);
        Assert.Single(status.Backups);
    }

    [AvaloniaFact]
    public async Task DxvksFileGone_SaysToSetItUpAgain()
    {
        var (window, viewModel) = await OpenWithDxvkAsync();

        _host.FileSystem.File.Delete(D3D9);
        await ReadAgainAsync(viewModel);
        window.UpdateLayout();

        Assert.Equal("DXVK's file isn't in your game folder any more, so it's off now. Set it up again to put it back.", Text(window, "DxvkPutBack"));
        Assert.True(Visible(window, "InstallDxvkButton"));
    }

    [AvaloniaFact]
    public async Task AnUndoneFix_StaysOutOfHistory_OnceANewerChangeIsMade()
    {
        var (_, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.Executable());
        await TurnOnLaaAsync(viewModel);
        await UndoNewestAsync(viewModel.Fixes.Status);

        await TurnOnLaaAsync(viewModel);

        Assert.Equal("Turned on 4 GB patch", Assert.Single(viewModel.Fixes.Status.Backups).Change);
    }

    /// <summary>The unfinished one isn't in the record yet, so its backup says which changes stand under it.</summary>
    [AvaloniaFact]
    public async Task WhileAChangeIsUnfinished_AnUndoneOneStillStaysOut()
    {
        var (_, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.Executable());
        var status = viewModel.Fixes.Status;
        await TurnOnLaaAsync(viewModel);
        await UndoNewestAsync(status);
        await TurnOnLaaAsync(viewModel);
        var newest = Assert.Single(status.Backups).Id;
        var records = _host.Resolve<IDeploymentRecordStore>();
        var target = (await records.LoadAsync(AppTestHost.InstallDirectory, TestContext.Current.CancellationToken)).Value;
        await records.SaveAsync(AppTestHost.InstallDirectory, DeploymentRecord.Empty, TestContext.Current.CancellationToken); // As it is until the change ends.
        await _host.Resolve<IApplyJournalStore>().StartAsync(new ApplyJournal(AppTestHost.InstallDirectory, newest, [], [], target, DeploymentRecord.Empty), TestContext.Current.CancellationToken);

        await ReadAgainAsync(viewModel);

        Assert.True(status.ChangeUnfinished);
        Assert.Equal(newest, Assert.Single(status.Backups).Id);
    }

    [AvaloniaFact]
    public async Task AnUndoneMod_StaysOutOfHistory_OnceANewerChangeIsMade()
    {
        var home = new HomeScenario(_host);
        var (_, viewModel) = await home.OpenAsync();
        var changes = viewModel.ModsTab.Changes;
        var before = changes.Backups.Select(b => b.Change).ToList();
        var mod = viewModel.Library.Mods.First(m => m.IsActive);
        var activation = viewModel.ModsTab.Activation;

        await activation.PlanChangeAsync(ModChangeKind.Deactivate, [mod], TestContext.Current.CancellationToken);
        await activation.ApplyCommand.ExecuteAsync(null);
        await UndoNewestAsync(changes);
        Assert.Equal(before, changes.Backups.Select(b => b.Change));
        await activation.PlanChangeAsync(ModChangeKind.Deactivate, [viewModel.Library.Mods.First(m => m.Id == mod.Id)], TestContext.Current.CancellationToken);
        await activation.ApplyCommand.ExecuteAsync(null);

        Assert.Equal(before.Count + 1, changes.Backups.Count);
        Assert.StartsWith("Turned off ", changes.Backups[0].Change, StringComparison.Ordinal);
        Assert.Equal(before, changes.Backups.Skip(1).Select(b => b.Change));
    }

    private static async Task TurnOnLaaAsync(MainWindowViewModel viewModel)
    {
        await viewModel.Fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);
        await viewModel.Fixes.Change.ApplyCommand.ExecuteAsync(null);
        Assert.True(viewModel.Fixes.Switches.LargeAddressAwareOn, viewModel.Fixes.Change.StatusMessage);
    }

    private static async Task UndoNewestAsync(RecoverableChangesViewModel changes)
    {
        await changes.RollBackToCommand.ExecuteAsync(changes.Backups[0]);
        await changes.ConfirmRollbackCommand.ExecuteAsync(null);
        Assert.False(changes.IsError, changes.StatusMessage);
    }

    private static async Task ReadAgainAsync(MainWindowViewModel viewModel)
    {
        await viewModel.Fixes.Status.RefreshAsync(TestContext.Current.CancellationToken);
        await viewModel.Fixes.Reading;
    }

    private async Task<(Views.MainWindow Window, MainWindowViewModel ViewModel)> OpenWithDxvkAsync()
    {
        _host.FileSystem.AddFile(_release, new MockFileData(FixFixtures.DxvkRelease("2.3")));
        var opened = await OpenFixesTabAsync(_host, FixFixtures.Executable());
        var change = opened.ViewModel.Fixes.Change;
        change.InstallDxvkCommand.Execute(null);
        _host.Picker.Enqueue(_release);
        await change.Setup.ChooseCommand.ExecuteAsync(null);
        await change.ApplyCommand.ExecuteAsync(null);
        Assert.True(opened.ViewModel.Fixes.Switches.DxvkOn, change.StatusMessage);
        return opened;
    }
}
