using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using DAORework.App.Views;
using Xunit;

namespace DAORework.App.Tests;

/// <summary><i>Remove from Library</i> on a library the size of the owner's, for a mod that is on among many (P2.6-81).</summary>
public sealed class RealScaleRemoveTests : IDisposable
{
    private const int Width = 720;
    private const int Height = 480;

    private readonly AppTestHost _host = new();
    private readonly RealScaleScenario _scenario;

    public RealScaleRemoveTests()
    {
        _scenario = new RealScaleScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task AModThatIsOn_AtTheSmallestSize_ShowsItsButton_AndLeavesTheRestAsTheyWere()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        window.Width = Width;
        window.Height = Height;
        var active = viewModel.ModsTab.Activation.ActiveModIds.ToList();
        var row = viewModel.Library.Mods.First(m => m.IsActive);
        var remove = viewModel.ModsTab.RemoveMod;

        await remove.PlanRemoveCommand.ExecuteAsync(row);
        Settle(window);

        Assert.True(remove.CanRemove, string.Join(" | ", remove.Preview.Problems.Select(p => p.Title)));
        Assert.Equal("It's on, so it's turned off first.", remove.Preview.Notes[0]);
        var button = window.GetLogicalDescendants().OfType<Button>().First(c => c.Name == "RemoveModButton");
        var bottom = button.TranslatePoint(default, window)!.Value.Y + button.Bounds.Height;
        Assert.InRange(bottom, 0, Height);
        Screenshots.Save(window, "real-scale-06-remove-from-library");

        await remove.RemoveCommand.ExecuteAsync(null);

        Assert.False(remove.IsError, remove.StatusMessage);
        Assert.DoesNotContain(viewModel.Library.Mods, m => m.Id == row.Id);
        Assert.Equal(active.Where(id => id != row.Id), viewModel.ModsTab.Activation.ActiveModIds);
    }

    private static void Settle(MainWindow window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }
}
