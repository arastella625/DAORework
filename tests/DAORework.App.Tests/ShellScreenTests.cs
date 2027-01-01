using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>
/// The window's shell (P2.11-07, ADR-0066 §1 and §4): the header, the profile menu with the sheet its last entry opens,
/// the change banner under the tabs, and the footer's way to History.
/// </summary>
public sealed class ShellScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public ShellScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    public void Dispose()
    {
        ((App)Avalonia.Application.Current!).Themes.Apply(AppThemes.Default);
        _host.Dispose();
    }

    [AvaloniaFact]
    public async Task TheHeader_ShowsItsWholeBackdrop_AndFitsTheSmallestWindow()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        viewModel.Profiles.StatusMessage = "Created profile 'Default'."; // As a profile just made says, under the picker.
        Settle(window);
        var play = Named<Button>(window, "LaunchButton");
        Assert.True(Named<TextBlock>(window, "ProfilesStatus").IsVisible);
        var (row, header) = (play.TranslatePoint(default, window)!.Value.Y, Named<HeaderBackdrop>(window, "HeaderBackdrop").Bounds.Height);
        viewModel.Profiles.StatusMessage = string.Empty;
        Settle(window);
        Assert.Equal((row, header), (play.TranslatePoint(default, window)!.Value.Y, Named<HeaderBackdrop>(window, "HeaderBackdrop").Bounds.Height)); // Nothing jumps.
        (window.Width, window.Height) = (window.MinWidth, window.MinHeight);
        Settle(window);

        Assert.Equal(104, Named<HeaderBackdrop>(window, "HeaderBackdrop").Bounds.Height);
        Assert.True(Right(play, window) <= window.MinWidth - 16);
        Assert.True(Right(Named<ComboBox>(window, "ProfileSelector"), window) < play.TranslatePoint(default, window)!.Value.X);
        Screenshots.Save(window, "p2.11-07-smallest");
    }

    [AvaloniaFact]
    public async Task TheChangeBanner_IsUnderTheTabs_TheOpenOneStillTold()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var finish = new TaskCompletionSource<int>();
        var running = viewModel.Change.RunAsync("Turn on 77 mods", _ => finish.Task);
        Settle(window);

        var banner = Named<Border>(window, "ChangeBanner");
        var tabs = window.FindControl<TabControl>("Pages")!.GetRealizedContainers().OfType<TabItem>().ToList();
        var top = banner.TranslatePoint(default, window)!.Value;
        var under = tabs[0].TranslatePoint(new Point(0, tabs[0].Bounds.Height), window)!.Value.Y;
        Assert.True(top.Y >= under && top.Y < under + 12, $"The banner starts at {top.Y}, and the tabs end at {under}.");
        Assert.Equal((0d, window.Bounds.Width), (top.X, banner.Bounds.Width));
        Assert.Equal("Turn on 77 mods", ControlAutomationPeer.CreatePeerForElement(Named<ProgressBar>(window, "ChangeProgress")).GetName());
        Assert.NotEqual(ColorOf(tabs[0]), ColorOf(tabs.Single(tab => tab.IsSelected)));
        Assert.Contains(banner.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == viewModel.Change.Detail);
        Assert.All(["LaunchButton", "OpenHistoryButton"], name => Assert.False(Named<Button>(window, name).IsEffectivelyEnabled, name));
        Assert.False(Named<ComboBox>(window, "ProfileSelector").IsEffectivelyEnabled);
        Screenshots.Save(window, "p2.11-07-change");

        finish.SetResult(1);
        await running;
    }

    [AvaloniaFact]
    public async Task TheFooter_GoesToHistory()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await viewModel.CheckingGame; // The footer says that instead, meanwhile.
        Settle(window);
        var link = Named<Button>(window, "OpenHistoryButton");
        Assert.NotEmpty(Assert.IsType<TextBlock>(link.Content).TextDecorations!); // Told apart by more than its colour.
        var at = link.TranslatePoint(new Point(link.Bounds.Width / 2, link.Bounds.Height / 2), window)!.Value;
        Assert.True(link.Bounds is { Width: >= 24, Height: >= 24 });

        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);

        Assert.Equal(MainWindowViewModel.HistoryPage, viewModel.SelectedPage);
    }

    [AvaloniaFact]
    public async Task Tab_GoesDownTheWindow_TheFooterLast()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await viewModel.CheckingGame;
        Settle(window);
        Named<Button>(window, "OpenHistoryButton").Focus();
        var visited = new List<object?>();
        for (var press = 0; press < 3; press++)
        {
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            var focused = window.FocusManager?.GetFocusedElement();
            visited.Add(focused is TabItem tab ? tab.Header : (focused as Control)?.Name);
        }

        Assert.Equal(["ProfileSelector", "LaunchButton", "Mods"], visited);
    }

    [AvaloniaFact]
    public async Task Play_SaysHowItWent_UnderTheRow()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        viewModel.Launch.StatusMessage = "Steam was asked to start the game.";
        Settle(window);

        Assert.True(Named<TextBlock>(window, "LaunchStatus").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task TheMenu_SaysItsNameToAScreenReader()
    {
        var (window, _) = await _scenario.OpenAsync();
        var peer = ControlAutomationPeer.CreatePeerForElement(Named<ComboBox>(window, "ProfileSelector"));

        Assert.Equal("Profile", peer.GetName());
    }

    // Opens the menu and chooses its last line.
    internal static ComboBox PickNew(Window window, bool byMouse = false)
    {
        var menu = Named<ComboBox>(window, "ProfileSelector");
        menu.Focus();
        window.KeyPressQwerty(PhysicalKey.F4, RawInputModifiers.None);
        Settle(window);
        Assert.True(menu.IsDropDownOpen);
        if (byMouse)
        {
            var line = menu.ContainerFromIndex(menu.ItemCount - 1)!;
            var root = TopLevel.GetTopLevel(line)!;
            var at = line.TranslatePoint(new Point(10, 10), root)!.Value;
            root.MouseDown(at, MouseButton.Left);
            root.MouseUp(at, MouseButton.Left);
        }
        else
        {
            window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        }

        Settle(window);
        return menu;
    }

    internal static void Settle(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    internal static AskSheet Sheet(Window window) =>
        window.GetVisualDescendants().OfType<NewProfileSheet>().Single().GetVisualDescendants().OfType<AskSheet>().Single();

    private static Color ColorOf(TabItem tab) => ((ISolidColorBrush)tab.GetVisualDescendants().OfType<TextBlock>().Single().Foreground!).Color;

    internal static double Right(Control control, Window window) => control.TranslatePoint(new Point(control.Bounds.Width, 0), window)!.Value.X;

    internal static T Named<T>(Window window, string name)
        where T : Control => window.GetVisualDescendants().OfType<T>().Single(control => control.Name == name);
}
