using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using Xunit;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>A mod's sheet down the window's right (P2.11-09, ADR-0066 §3), among the seventy of a real library.</summary>
public sealed class AboutModSheetScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task ClosedByEscape_TheKeyboardIsBackOnTheMod_OrOnTheOneNextWentTo()
    {
        var (window, viewModel, about) = await OpenAsync();
        var mods = viewModel.ModsTab.Filter.VisibleMods;
        var first = window.GetVisualDescendants().OfType<Button>().First(button => button.Name == "ModDetails");

        await PressAsync(window, first, () => about.IsOpen);
        Assert.Same(mods[0], about.Mod);
        Assert.True(Find<ItemsControl>(window, "LibraryMods").IsEffectivelyVisible);
        PressEscape(window);
        Assert.False(about.IsOpen);
        Assert.Same(mods[0], Focused(window).DataContext);

        await PressAsync(window, first, () => about.IsOpen);
        for (var next = 0; next < 30; next++)
        {
            about.NextCommand.Execute(null);
        }

        PressEscape(window);
        Assert.Equal("ModDetails", Focused(window).Name);
        Assert.Same(mods[30], Focused(window).DataContext); // Its row wasn't even drawn when the sheet opened.
    }

    [AvaloniaFact]
    public async Task PreviousAndNext_GoThroughTheListAsItShows()
    {
        var (window, viewModel, about) = await OpenAsync();
        var filter = viewModel.ModsTab.Filter;
        filter.SearchText = "hair";
        var shown = filter.VisibleMods.ToList();
        Assert.InRange(shown.Count, 3, 20);

        about.OpenCommand.Execute(shown[0]);
        Settle(window);
        Assert.False(Find<Button>(window, "PreviousModButton").IsEffectivelyEnabled);
        Assert.Equal("NextModButton", Focused(window).Name);
        foreach (var mod in shown.Skip(1))
        {
            await PressAsync(window, "NextModButton");
            Assert.Same(mod, about.Mod);
        }

        Assert.False(Find<Button>(window, "NextModButton").IsEffectivelyEnabled);
        Assert.Equal("PreviousModButton", Focused(window).Name); // Not lost with the button that went off.
        about.PreviousCommand.Execute(null);
        Assert.Same(shown[^2], about.Mod);

        Assert.True(Find<Button>(window, "NextModButton").IsEffectivelyEnabled);
        filter.SearchText = "nothing is called this"; // So it isn't in the list now.
        Assert.False(Find<Button>(window, "PreviousModButton").IsEffectivelyEnabled);
        Assert.False(Find<Button>(window, "NextModButton").IsEffectivelyEnabled);
        Assert.True(about.IsOpen);
    }

    [AvaloniaFact]
    public async Task AClickOnTheListBesideIt_ClosesIt_AndOneInsideDoesnt()
    {
        var (window, viewModel, about) = await OpenAsync();
        about.OpenCommand.Execute(viewModel.Library.Mods[3]);
        Settle(window);

        Click(window, new Point(window.Width - 260, window.Height - 60));
        Assert.True(about.IsOpen);

        Click(window, new Point(60, 135)); // Home's tab is under it.
        Assert.False(about.IsOpen);
        Assert.Equal(MainWindowViewModel.ModsPage, viewModel.SelectedPage);
    }

    [AvaloniaFact]
    public async Task APreview_ComesUpOverIt_AndGivesTheKeyboardBackToItsSwitch()
    {
        var (window, viewModel, about) = await OpenAsync();
        var activation = viewModel.ModsTab.Activation;
        about.OpenCommand.Execute(viewModel.Library.Mods.Single(mod => mod.Title == "Better Lashes"));
        Settle(window);

        await PressAsync(window, "AboutTurnOn", () => activation.Preview.Title is not null && !activation.IsBusy);
        Assert.Equal("ApplyPlanButton", Focused(window).Name);
        PressEscape(window);

        Assert.Null(activation.Preview.Title);
        Assert.True(about.IsOpen); // Escape closes one sheet at a time.
        Assert.Equal("AboutTurnOn", Focused(window).Name);

        await PressAsync(window, "AboutTurnOn", () => activation.Preview.Title is not null && !activation.IsBusy);
        await PressAsync(window, "ApplyPlanButton", () => about.Mod!.IsActive && !activation.IsBusy);
        Settle(window);
        Assert.Equal("AboutSheet", Focused(window).FindAncestorOfType<Card>()?.Name); // The switch pressed is gone, but not the sheet.
    }

    [AvaloniaFact]
    public async Task ItSaysWhatWasJustSaidOfItsMod_AndNothingOfTheOneBefore()
    {
        var (window, viewModel, about) = await OpenAsync();
        var (tab, said) = (viewModel.ModsTab, viewModel.ModsTab.Said);
        about.OpenCommand.Execute(viewModel.Library.Mods.Single(mod => mod.Title == "Better Lashes"));

        await tab.Activation.ActivateCommand.ExecuteAsync(about.Mod);
        await tab.Activation.ApplyCommand.ExecuteAsync(null);
        Settle(window);
        Assert.Equal("Done. You can undo it in History.", Shown<TextBlock>(window, "AboutStatus").Text);
        Assert.True(about.Mod!.IsActive);

        tab.KeepCopy.StatusMessage = "Kept the newer copy.";
        tab.Activation.StatusMessage = string.Empty;
        Assert.Equal("Kept the newer copy.", said.Text); // One with nothing more to say doesn't take back another's words.
        tab.KeepCopy.StatusMessage = string.Empty;
        Assert.Empty(said.Text);
        tab.KeepCopy.StatusMessage = "Kept the newer copy.";

        about.NextCommand.Execute(null);
        Settle(window);
        Assert.Empty(said.Text);
        Assert.False(Find<TextBlock>(window, "AboutStatus").IsVisible);
    }

    [AvaloniaFact]
    public async Task ItSlidesInOnce_WithMotionOn_AndTheNextModStartsAtItsTop()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel, about) = await OpenAsync();
        (window.MinHeight, window.Height) = (0, 260); // So even a mod with little to say scrolls.
        about.OpenCommand.Execute(viewModel.Library.Mods[3]);
        Settle(window);
        var sheet = Find<Card>(window, "AboutSheet").FindAncestorOfType<AskSheet>()!;
        Assert.Contains("arriving", sheet.Classes);

        var scroller = Find<ScrollViewer>(window, "AboutScroller");
        scroller.Offset = new Vector(0, 10);
        Settle(window);
        Assert.Equal(10, scroller.Offset.Y);
        about.NextCommand.Execute(null);
        Settle(window);
        Assert.Equal(0, scroller.Offset.Y);

        about.CloseCommand.Execute(null);
        await viewModel.Home.Motion.Saving;
        viewModel.Home.Motion.Picked = (int)DAORework.Core.Preferences.MotionChoice.Off;
        about.OpenCommand.Execute(viewModel.Library.Mods[3]);
        Assert.DoesNotContain("arriving", sheet.Classes);
        await viewModel.Home.Motion.Saving;
    }

    private static Control Focused(Window window) => Assert.IsAssignableFrom<Control>(window.FocusManager?.GetFocusedElement());

    private static void PressEscape(Window window)
    {
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        window.KeyReleaseQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Settle(window);
    }

    private static void Click(Window window, Point at)
    {
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Settle(window);
    }

    private static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private async Task<(MainWindow Window, MainWindowViewModel ViewModel, AboutModViewModel About)> OpenAsync()
    {
        var (window, viewModel) = await new RealScaleScenario(_host).OpenAsync();
        await viewModel.CheckingGame;
        viewModel.SelectedPage = MainWindowViewModel.ModsPage;
        Settle(window);
        return (window, viewModel, viewModel.Library.About);
    }
}
