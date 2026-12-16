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
    public async Task NewProfile_PickedFromTheMenu_AsksForANameInTheMiddle_AndMakesIt()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var menu = PickNew(window, byMouse: true);

        Assert.True(viewModel.Profiles.IsNaming);
        Assert.Equal("Default", viewModel.Profiles.SelectedProfile);
        Assert.Equal(("Default", "Default"), (menu.SelectedItem?.ToString(), menu.SelectionBoxItem?.ToString())); // Chosen, and shown.
        var card = Sheet(window).GetVisualDescendants().OfType<Card>().Single();
        Assert.Equal(window.Bounds.Width / 2, Right(card, window) - (card.Bounds.Width / 2), 1.0);
        Assert.Equal("NewProfileName", (window.FocusManager?.GetFocusedElement() as TextBox)?.Name);
        Screenshots.Save(window, "p2.11-07-new-profile");

        window.KeyTextInput("Second run");
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        await (viewModel.Profiles.CreateProfileCommand.ExecutionTask ?? Task.CompletedTask);
        Settle(window);

        Assert.False(viewModel.Profiles.IsNaming);
        Assert.Equal("Second run", menu.SelectedItem?.ToString());
        Assert.Equal(["Default", "Second run", "New profile…"], menu.Items.Select(entry => entry?.ToString()));
        Assert.Same(menu, window.FocusManager?.GetFocusedElement());
    }

    [AvaloniaFact]
    public async Task TheSheet_KeepsTheKeyboardInside_UntilEscape()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var menu = PickNew(window);
        var sheet = Sheet(window);
        Assert.Equal(("Default", "Default"), (menu.SelectedItem?.ToString(), menu.SelectionBoxItem?.ToString())); // Chosen, and shown.
        var visited = new List<string?>();
        for (var press = 0; press < 5; press++)
        {
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            var focused = Assert.IsAssignableFrom<Control>(window.FocusManager?.GetFocusedElement());
            Assert.True(sheet.IsVisualAncestorOf(focused), $"Tab left the sheet for {focused}.");
            visited.Add(focused.Name);
        }

        Assert.Equal(["CreateProfileButton", "CancelNewProfileButton", "NewProfileName", "CreateProfileButton", "CancelNewProfileButton"], visited);
        window.MouseDown(new(40, 300), MouseButton.Left); // On the veil: nothing under it is pressed, and Escape still works.
        window.MouseUp(new(40, 300), MouseButton.Left);

        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Settle(window);

        Assert.False(viewModel.Profiles.IsNaming);
        Assert.Equal(["Default"], viewModel.Profiles.Profiles);
        Assert.Same(menu, window.FocusManager?.GetFocusedElement());
    }

    [AvaloniaFact]
    public async Task ReachedWithTheMenuClosed_NewProfileDoesNothing()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var menu = Named<ComboBox>(window, "ProfileSelector");
        menu.Focus();

        window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
        Settle(window);

        Assert.False(viewModel.Profiles.IsNaming);
        Assert.Equal(("Default", "Default"), (menu.SelectedItem?.ToString(), menu.SelectionBoxItem?.ToString())); // Chosen, and shown.
        Assert.Equal("Default", viewModel.Profiles.SelectedProfile);
    }

    [AvaloniaFact]
    public async Task WithNoProfile_TheHeaderHasAButtonForOne()
    {
        var viewModel = _host.Resolve<MainWindowViewModel>();
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        Assert.False(Named<Button>(window, "FirstProfileButton").IsVisible); // Not before the list has been read.
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        Settle(window);

        var first = Named<Button>(window, "FirstProfileButton");
        Assert.True(first.IsVisible);
        Assert.False(Named<ComboBox>(window, "ProfileSelector").IsVisible);
        Screenshots.Save(window, "p2.11-07-no-profile");
        first.Command!.Execute(null);
        viewModel.Profiles.NewProfileName = "Mine";
        await viewModel.Profiles.CreateProfileCommand.ExecuteAsync(null);
        Settle(window);

        Assert.False(first.IsVisible);
        Assert.Equal("Mine", Named<ComboBox>(window, "ProfileSelector").SelectedItem?.ToString());
    }

    [AvaloniaFact]
    public async Task ABadName_IsSaidOnTheSheet_AndNotBehindIt()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        PickNew(window);

        viewModel.Profiles.NewProfileName = "default "; // Taken: the same file on disk.
        await viewModel.Profiles.CreateProfileCommand.ExecuteAsync(null);
        Settle(window);

        Assert.True(viewModel.Profiles.IsNaming);
        Assert.Equal("You already have a profile called Default. Give this one another name.", Named<TextBlock>(window, "NewProfileStatus").Text);
        Assert.False(Named<TextBlock>(window, "ProfilesStatus").IsVisible);
        Screenshots.Save(window, "p2.11-07-name-taken");

        viewModel.Profiles.CancelNewProfileCommand.Execute(null);
        Assert.False(viewModel.Profiles.IsError);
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
        var at = link.TranslatePoint(new Point(link.Bounds.Width / 2, link.Bounds.Height / 2), window)!.Value;
        Assert.True(link.Bounds is { Width: >= 24, Height: >= 24 });

        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);

        Assert.Equal(MainWindowViewModel.HistoryPage, viewModel.SelectedPage);
    }

    [AvaloniaFact]
    public async Task TheMenu_SaysItsNameToAScreenReader()
    {
        var (window, _) = await _scenario.OpenAsync();
        var peer = ControlAutomationPeer.CreatePeerForElement(Named<ComboBox>(window, "ProfileSelector"));

        Assert.Equal("Profile", peer.GetName());
    }

    // Opens the menu and chooses its last line.
    private static ComboBox PickNew(Window window, bool byMouse = false)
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

    private static void Settle(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private static AskSheet Sheet(Window window) => window.GetVisualDescendants().OfType<AskSheet>().Single();

    private static Color ColorOf(TabItem tab) => ((ISolidColorBrush)tab.GetVisualDescendants().OfType<TextBlock>().Single().Foreground!).Color;

    private static double Right(Control control, Window window) => control.TranslatePoint(new Point(control.Bounds.Width, 0), window)!.Value.X;

    private static T Named<T>(Window window, string name)
        where T : Control => window.GetVisualDescendants().OfType<T>().Single(control => control.Name == name);
}
