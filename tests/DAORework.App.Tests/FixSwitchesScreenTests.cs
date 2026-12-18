using System.IO.Abstractions.TestingHelpers;
using Avalonia.Headless.XUnit;
using DAORework.App.ViewModels;
using DAORework.Core.Common;
using DAORework.Core.Fixes;
using Xunit;
using static DAORework.App.Tests.FixesScreenTests;

namespace DAORework.App.Tests;

/// <summary>What the 4 GB card shows besides its switch (ADR-0023, M4), and DXVK's sheet when a plan is late or fails.</summary>
public sealed class FixSwitchesScreenTests : IDisposable
{
    private static readonly string _release = MockUnixSupport.Path(@"C:\Users\Me\Downloads\dxvk-2.3.zip");

    private readonly AppTestHost _host = new();

    private static string Exe => GamePaths.GameExecutable(AppTestHost.InstallDirectory);

    public void Dispose() => _host.Dispose();

    /// <summary>Patched before ADR-0023, so Steam won't start it: the switch is the way to take the patch off.</summary>
    [AvaloniaFact]
    public async Task OnSteamsCopy_APatchDAOReworkApplied_KeepsItsSwitch_ToTakeItOff()
    {
        var (window, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.Executable());
        await viewModel.Fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);
        await viewModel.Fixes.Change.ApplyCommand.ExecuteAsync(null);
        await viewModel.Fixes.Reading;

        viewModel.Fixes.Switches.SteamLocked = true;
        window.UpdateLayout();

        Assert.True(Visible(window, "RemoveLaaButton"));
        Assert.False(Visible(window, "LaaLocked"));
    }

    [AvaloniaFact]
    public async Task OnSteamsCopy_APatchPutBack_IsntOfferedAgain()
    {
        var (_, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.Executable());
        var switches = viewModel.Fixes.Switches;
        await viewModel.Fixes.Reading;

        switches.Show([new AppliedFixRow("4 GB patch", false, FixIds.LargeAddressAware)]);
        Assert.Contains("Turn it on again", switches.LargeAddressAwarePutBack, StringComparison.Ordinal);
        switches.SteamLocked = true;

        Assert.Null(switches.LargeAddressAwarePutBack);
        Assert.True(switches.ShowsLock);
    }

    [AvaloniaFact]
    public async Task AFlagAnotherToolSet_IsSaidAsOn_WithNoSwitch()
    {
        var (window, _) = await OpenFixesTabAsync(_host, FixFixtures.FlaggedExecutable());
        window.UpdateLayout();

        Assert.True(Visible(window, "LaaSetElsewhere"));
        Assert.True(Visible(window, "LaaElsewhereLine"));
        Assert.False(Visible(window, "ApplyLaaButton"));
        Assert.False(Visible(window, "LaaLocked"));
        Screenshots.Save(window, "fixes-set-elsewhere");
    }

    [AvaloniaFact]
    public async Task ANewGameFolder_IsReadAgain()
    {
        var (_, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.SteamExecutable());
        Assert.True(viewModel.Fixes.Switches.SteamLocked);

        _host.FileSystem.AddFile(Exe, new MockFileData(FixFixtures.Executable())); // As a GOG copy's, say.
        viewModel.Profile.Paths.AfterSave!(); // Set by the window: what saving a game folder runs.

        await HomeScenario.UntilAsync(() => !viewModel.Fixes.Switches.SteamLocked);
        await viewModel.Fixes.Reading;
        Assert.False(viewModel.Fixes.Switches.SteamLocked);
    }

    [AvaloniaFact]
    public async Task AFixDAOReworkDoesntKnow_IsStillSaid()
    {
        var (window, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.Executable());

        viewModel.Fixes.Switches.Show([new AppliedFixRow("Better Shadows 1.2", true, null)]);
        window.UpdateLayout();

        Assert.Equal("Also on through DAORework: Better Shadows 1.2.", Text(window, "OtherFixes"));
    }

    [AvaloniaFact]
    public async Task Cancelled_WhileItsPlanIsWorkedOut_TheSheetStaysShut()
    {
        _host.FileSystem.AddFile(_release, new MockFileData(FixFixtures.DxvkRelease("2.3")));
        var (_, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.Executable());
        var change = viewModel.Fixes.Change;
        change.InstallDxvkCommand.Execute(null);
        var reading = new TaskCompletionSource();
        change.BeforeWorkAsync = () => reading.Task;
        _host.Picker.Enqueue(_release);

        var choosing = change.Setup.ChooseCommand.ExecuteAsync(null);
        change.CancelPlanCommand.Execute(null);
        reading.SetResult();
        await choosing;

        Assert.False(change.IsOpen);
        Assert.Null(change.PlanTitle);
        Assert.Null(change.Setup.Chosen);
        Assert.False(change.ApplyCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public async Task WhatGoesWrongUnexpectedly_WhileDxvkIsSetUp_IsSaidOnItsSheet()
    {
        _host.FileSystem.AddFile(_release, new MockFileData(FixFixtures.DxvkRelease("2.3")));
        var (_, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.Executable());
        var change = viewModel.Fixes.Change;
        change.InstallDxvkCommand.Execute(null);
        change.BeforeWorkAsync = () => throw new InvalidOperationException("Something nobody planned for.");
        _host.Picker.Enqueue(_release);

        await change.Setup.ChooseCommand.ExecuteAsync(null);

        Assert.True(change.IsOpen);
        Assert.True(change.Setup.IsError);
        Assert.Contains("doesn't know why", change.Setup.StatusMessage, StringComparison.Ordinal);
        Assert.Null(change.Setup.Chosen);
        Assert.Equal(string.Empty, change.StatusMessage);
    }
}
