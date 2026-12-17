using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>The Mods page with a real library's number of mods, and what a player does there with the keyboard (P2.11-09).</summary>
internal static class ModsListScenario
{
    public static async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenModsAsync(AppTestHost host)
    {
        var (window, viewModel) = await new RealScaleScenario(host).OpenAsync();
        await viewModel.CheckingGame;
        viewModel.SelectedPage = MainWindowViewModel.ModsPage;
        Settle(window);
        return (window, viewModel);
    }

    public static Control Focused(Window window) => Assert.IsAssignableFrom<Control>(window.FocusManager?.GetFocusedElement());

    public static string? NameOf(Control control) => ControlAutomationPeer.CreatePeerForElement(control).GetName();

    public static Button Tile(Window window, ModKindFilter kind) =>
        window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "KindTile" && b.DataContext is SetupPart part && part.Kind == kind);

    public static IEnumerable<Panel> Picked(Window window) => window.GetVisualDescendants().OfType<Panel>().Where(p => p.Name == "PickedTile" && p.IsVisible);

    /// <summary>The button a mod's name is, in <i>List</i> or on its card.</summary>
    public static Button NameButton(Window window, LibraryModRow mod, bool asCards) =>
        window.GetVisualDescendants().OfType<Button>().First(b => b.Name == (asCards ? "CardName" : "ModDetails") && b.DataContext == mod);

    public static void Press(Window window, PhysicalKey key)
    {
        window.KeyPressQwerty(key, RawInputModifiers.None);
        window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Settle(window);
    }

    public static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }
}
