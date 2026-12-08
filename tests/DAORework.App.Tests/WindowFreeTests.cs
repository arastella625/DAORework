using Avalonia.Headless.XUnit;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>
/// The window's thread only shows things: reading, comparing, planning and changing run off it, so a press shows at once
/// and highlights keep up (P2.6-48, ADR-0061). Checked at real scale on the made-up disk, which notes any file the
/// window's thread reaches.
/// </summary>
public sealed class WindowFreeTests : IDisposable
{
    private readonly AppTestHost _host = new();

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task PickingAProfile_ReachesNoFileOnTheWindowsThread()
    {
        var (_, viewModel) = await new RealScaleScenario(_host).OpenAsync(withCopies: true);
        _host.FileSystem.Watching = true;

        await viewModel.SelectProfileAsync("Default", TestContext.Current.CancellationToken);

        AssertNothingOnTheWindowsThread();
    }

    [AvaloniaFact]
    public async Task TurningAModOn_PlansAppliesAndRefreshes_OffTheWindowsThread()
    {
        var (_, viewModel) = await new RealScaleScenario(_host).OpenAsync(withCopies: true);
        var tab = viewModel.ModsTab;
        _host.FileSystem.Watching = true;

        tab.Library.Mods.First(m => !m.IsActive && m.Copy is null).IsSelected = true;
        await tab.Selection.ActivateSelectedCommand.ExecuteAsync(null);
        await tab.Activation.ApplyCommand.ExecuteAsync(null);

        Assert.False(tab.Activation.IsError, tab.Activation.StatusMessage);
        Assert.Contains(tab.Library.Mods, m => m.IsActive);
        AssertNothingOnTheWindowsThread();
    }

    private void AssertNothingOnTheWindowsThread() =>
        Assert.True(_host.FileSystem.OnWindowThread.Count == 0, "Reached a file on the window's thread: " + string.Join("; ", _host.FileSystem.OnWindowThread));
}
