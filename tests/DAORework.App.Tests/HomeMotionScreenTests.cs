using System.Reflection;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Platform;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Application.Abstractions;
using DAORework.Core.Preferences;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>
/// <i>Motion</i> in the real window (ADR-0057 §3 and §4): Home's mark moves as Windows or the player says, only while the
/// window is active, and the choice is remembered.
/// </summary>
public sealed class HomeMotionScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public HomeMotionScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task TheMark_FollowsWindows_UntilThePlayerPicks_AndThePickIsKept()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel) = await OpenHomeAsync();
        Assert.NotNull(Mark(window).Player.Strip);

        _host.Animations.AreOn = false; // Turned off in Windows, and back to DAORework.
        FromWindows(window, "Deactivated");
        FromWindows(window, "Activated");
        Assert.False(viewModel.Home.Motion.IsWanted);
        Assert.Null(Mark(window).Player.Strip);

        viewModel.SelectedPage = MainWindowViewModel.SettingsPage;
        window.UpdateLayout();
        var picker = window.GetVisualDescendants().OfType<ComboBox>().Single(box => box.Name == "MotionPicker");
        Assert.Equal("Follow Windows", picker.SelectedItem);
        window.CaptureRenderedFrame()?.Dispose(); // The theme list brings its pick into view on the first frame, which would undo the scroll.
        ModsTabScenario.Show<MotionSettingsPanel>(window);
        Screenshots.Save(window, "p2.11-02-settings-motion");

        picker.SelectedItem = "On";
        await viewModel.Home.Motion.Saving;
        Assert.True(viewModel.Home.Motion.IsWanted);
        Assert.Equal(MotionChoice.On, (await _host.Resolve<IPreferencesStore>().LoadAsync(TestContext.Current.CancellationToken)).Value.Motion);

        picker.SelectedItem = "Off";
        _host.Animations.AreOn = true;
        viewModel.Home.Motion.Refresh();
        Assert.False(viewModel.Home.Motion.IsWanted); // The pick wins over Windows.
        await viewModel.Home.Motion.Saving;

        var again = _host.Resolve<MotionViewModel>();
        await again.LoadAsync(TestContext.Current.CancellationToken);
        Assert.Equal((int)MotionChoice.Off, again.Picked);
        Assert.False(again.IsWanted);
    }

    /// <summary>Found by the review of #378: while a profile loads its library looks empty, and the signpost swung for that.</summary>
    [AvaloniaFact]
    public async Task AtTheStart_OnlyTheHeadlineItEndsOnArrives()
    {
        _host.Animations.AreOn = true;
        var (first, before) = await new RealScaleScenario(_host).OpenAsync(); // With no mods of its own, the library looks no different while it loads.
        await before.Home.Guide.SkipCommand.ExecuteAsync(null);
        await before.CheckingGame;
        first.Close();

        var viewModel = _host.Resolve<MainWindowViewModel>();
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        await viewModel.CheckingGame;

        Assert.StartsWith("4 mods are in your game.", viewModel.Home.Card.Sentence, StringComparison.Ordinal);
        Assert.NotNull(Mark(window).Player.Strip); // It hasn't swung already, for a headline that was never true.
        window.Close();
    }

    [AvaloniaFact]
    public async Task InTheBackground_TheMarkIsStill()
    {
        _host.Animations.AreOn = true;
        var (window, _) = await OpenHomeAsync();
        Assert.True(window.IsActive);
        Assert.NotNull(Mark(window).Player.Strip);

        FromWindows(window, "Deactivated"); // As another window comes forward.
        Assert.False(window.IsActive);
        Assert.Null(Mark(window).Player.Strip);

        FromWindows(window, "Activated");
        Assert.True(window.IsActive);
        Assert.Null(Mark(window).Player.Strip); // The signpost has swung already, and has no loop.
    }

    // The headless host never takes a window's focus away, so this sends what Windows would. Avalonia keeps the callbacks to itself.
    private static void FromWindows(Window window, string callback) =>
        ((Action)typeof(IWindowBaseImpl).GetProperty(callback, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.GetValue(window.PlatformImpl)!)();

    private static TintedMask Mark(Window window) =>
        window.GetVisualDescendants().OfType<TintedMask>().Single(mask => mask.Name == "HeadlineMark");

    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenHomeAsync()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await viewModel.CheckingGame;
        await viewModel.Home.Guide.SkipCommand.ExecuteAsync(null); // The guide stands in the headline's place until then.
        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        window.UpdateLayout();
        return (window, viewModel);
    }
}
