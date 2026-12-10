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

        var chosen = tab.Library.Mods.First(m => !m.IsActive && m.Copy is null);
        chosen.IsSelected = true;
        await tab.Selection.ActivateSelectedCommand.ExecuteAsync(null);
        await tab.Activation.ApplyCommand.ExecuteAsync(null);

        Assert.False(tab.Activation.IsError, tab.Activation.StatusMessage);
        Assert.True(tab.Library.Mods.Single(m => m.Id == chosen.Id).IsActive);
        AssertNothingOnTheWindowsThread();
    }

    [AvaloniaFact]
    public async Task APickMadeWhileTheLastIsStillReading_WaitsForItToEnd()
    {
        var (_, viewModel) = await new RealScaleScenario(_host).OpenAsync(withCopies: true);
        var reads = _host.LibraryReads!;
        var held = new TaskCompletionSource();
        (reads.Reads, reads.Hold) = (0, held);

        var first = viewModel.SelectProfileAsync("Default", TestContext.Current.CancellationToken);
        var second = viewModel.SelectProfileAsync("Default", TestContext.Current.CancellationToken);
        await Task.WhenAny(second, Task.Delay(500, TestContext.Current.CancellationToken)); // Time enough to reach the Library, if it didn't wait.

        Assert.Equal(1, reads.Reads);
        Assert.False(second.IsCompleted);

        held.SetResult();
        await Task.WhenAll(first, second);
        Assert.Equal(2, reads.Reads);
    }

    private void AssertNothingOnTheWindowsThread() =>
        Assert.True(_host.FileSystem.OnWindowThread.Count == 0, "Reached a file on the window's thread: " + string.Join("; ", _host.FileSystem.OnWindowThread));
}
