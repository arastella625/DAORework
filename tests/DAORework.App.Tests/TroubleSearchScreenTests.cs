using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using Xunit;
using static DAORework.App.Tests.HomeScenario;
using static DAORework.App.Tests.TroubleScenario;

namespace DAORework.App.Tests;

/// <summary>A search for the problem mod on Fixes when going back is blocked, and at real scale (M4).</summary>
public sealed class TroubleSearchScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly TroubleScenario _scenario;

    public TroubleSearchScreenTests()
    {
        _scenario = new TroubleScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task PutEverythingBack_Blocked_ShowsForget_WhichLeavesTheModsAsTheyAre()
    {
        var (window, viewModel) = await _scenario.OpenOnFixesAsync();
        var trouble = viewModel.Fixes.Trouble!;
        var before = _scenario.Placed();
        await StartAsync(trouble);
        foreach (var gone in before.Except(_scenario.Placed()))
        {
            _host.FileSystem.Directory.CreateDirectory(Path.GetDirectoryName(gone)!); // A placed file always sits in a folder.
            _host.FileSystem.File.WriteAllText(gone, "another tool's"); // Where a mod off this round goes back.
        }

        var on = viewModel.ModsTab.Activation.ActiveModIds.ToList();

        await trouble.Search.PutBackCommand.ExecuteAsync(null);
        Assert.False(trouble.Search.CanApply);
        trouble.Search.CancelPlanCommand.Execute(null);
        Settle(window);
        Assert.True(Shown<Button>(window, "ForgetSearchButton").IsEffectivelyVisible);

        await trouble.Search.ForgetCommand.ExecuteAsync(null);

        Assert.True(trouble.Search.IsIdle);
        Assert.False(trouble.Search.BackIsBlocked);
        Assert.Equal(on, viewModel.ModsTab.Activation.ActiveModIds);
    }

    [AvaloniaFact]
    public async Task AtRealScale_ARoundShowsEveryModItTests()
    {
        var (window, viewModel) = await new RealScaleScenario(_host).OpenAsync();
        await RealScaleScenario.TurnOnEverythingAsync(viewModel);
        await viewModel.ModsTab.Activation.LeaveOutCommand.ExecuteAsync(null);
        await viewModel.ModsTab.Activation.ApplyCommand.ExecuteAsync(null);
        var trouble = viewModel.Fixes.Trouble!;
        await StartAsync(trouble);
        viewModel.SelectedPage = MainWindowViewModel.FixesPage;
        Settle(window);

        Assert.True(trouble.Suspects.Count > 40, $"{trouble.Suspects.Count} pictures.");
        Assert.Equal(trouble.Suspects.Count, Shown<ItemsControl>(window, "Suspects").GetVisualDescendants().OfType<ModThumb>().Count());
        var warning = Shown<TextBlock>(window, "DontSave");
        var foot = warning.TranslatePoint(new Point(0, warning.Bounds.Height), window)!.Value.Y;
        Assert.InRange(foot, 0, window.ClientSize.Height * 0.75); // In sight without scrolling, however many pictures there are.
        Screenshots.Save(window, "fixes-find-round-real-scale");
    }
}
