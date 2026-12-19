using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>The main screens with nearly every mod of <see cref="RealScaleLibrary"/> on.</summary>
public sealed class RealScaleScreensTests : IDisposable
{
    private const int MaxRows = 40;

    private readonly AppTestHost _host = new();
    private readonly RealScaleScenario _scenario;

    public RealScaleScreensTests()
    {
        _scenario = new RealScaleScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task ToBottom_WithNearlyEveryModOn_BringsThePreviewAndApplyIntoView()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await RealScaleScenario.TurnOnEverythingAsync(viewModel);
        var activation = viewModel.ModsTab.Activation;
        await activation.LeaveOutCommand.ExecuteAsync(null);
        await activation.ApplyCommand.ExecuteAsync(null);
        ModsTabScenario.Show<LoadOrderPanel>(window);
        window.UpdateLayout();
        var order = viewModel.ModsTab.LoadOrder;

        await order.MoveToPlaceAsync(order.Order[0], order.Order.Count - 1);
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        var apply = window.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "ApplyOrderButton");
        var top = apply.TranslatePoint(default, window)!.Value.Y;
        Assert.True(order.IsReordered);
        Assert.True(apply.IsEffectivelyVisible);
        Assert.InRange(top, 0, window.Bounds.Height - apply.Bounds.Height);
        Screenshots.Save(window, "real-scale-screen-arrange-moved");
    }

    [AvaloniaFact]
    public async Task ModRows_AreOneLine_AndTheNameOpensTheModsSheetBesideThem()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        ModsTabScenario.Show<LibraryPanel>(window);
        window.UpdateLayout();
        var list = window.GetLogicalDescendants().OfType<ItemsControl>().First(i => i.Name == "LibraryMods");
        Assert.InRange(list.ContainerFromIndex(0)!.Bounds.Height, 1, 46);

        viewModel.ModsTab.Library.About.OpenCommand.Execute(viewModel.Library.Mods[0]);
        window.UpdateLayout();
        Screenshots.Save(window, "real-scale-about");

        Assert.True(list.IsEffectivelyVisible); // Still there beside it.
        var sheet = window.GetVisualDescendants().OfType<Card>().Single(card => card.Name == "AboutSheet");
        Assert.Equal(new Rect(window.Width - 520, 0, 520, window.Height), new Rect(sheet.TranslatePoint(default, window)!.Value, sheet.Bounds.Size));
    }

    [AvaloniaFact]
    public async Task EveryMainScreen_WithNearlyEveryModOn_StaysReadable()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await RealScaleScenario.TurnOnEverythingAsync(viewModel);
        var activation = viewModel.ModsTab.Activation;
        await activation.LeaveOutCommand.ExecuteAsync(null);
        await activation.ApplyCommand.ExecuteAsync(null);
        Assert.False(activation.IsError, activation.StatusMessage);

        var order = viewModel.ModsTab.LoadOrder;
        Assert.True(order.Conflicts.Count > MaxRows);
        Assert.InRange(order.SharedRows.Count, 1, MaxRows);
        Assert.Contains(order.Order, r => r.Name == "Rules core");
        Assert.StartsWith("On now: 66 mods", viewModel.ModsTab.Changes.Summary, StringComparison.Ordinal);

        ModsTabScenario.Show<LibraryPanel>(window);
        Screenshots.Save(window, "real-scale-screen-mods");
        ModsTabScenario.Show<CombinedFilesPanel>(window);
        Screenshots.Save(window, "real-scale-screen-combined");
        ModsTabScenario.Show<LoadOrderPanel>(window);
        Screenshots.Save(window, "real-scale-screen-arrange");
        ModsTabScenario.Show<ChangesPanel>(window);
        Screenshots.Save(window, "real-scale-screen-history");

        await viewModel.CheckingGame; // Checked again after the change, in the background (ADR-0050 §1).
        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        window.UpdateLayout();

        // The guide was on Home when the window opened, and stays on its step, done now, with Next to go on (ADR-0072 §4).
        Assert.True(viewModel.Home.Guide.IsDone);
        Assert.Equal("Next", viewModel.Home.Guide.NextLabel);
        Assert.Single(VisibleButtons(window, "GuideButton"));
        Assert.Empty(VisibleButtons(window, "HeadlineButton"));
        Screenshots.Save(window, "real-scale-screen-home-guide");

        await viewModel.Home.Guide.SkipCommand.ExecuteAsync(null);
        window.UpdateLayout();
        Assert.Single(VisibleButtons(window, "HeadlineButton"));
        Screenshots.Save(window, "real-scale-screen-home");
    }

    // On screen: a card never shown has its content in the logical tree only, where nothing above it is hidden.
    private static List<Button> VisibleButtons(Window window, string name) =>
        [.. window.GetLogicalDescendants().OfType<Button>().Where(b => b.Name == name && b.IsEffectivelyVisible && TopLevel.GetTopLevel(b) == window).Distinct()];
}
