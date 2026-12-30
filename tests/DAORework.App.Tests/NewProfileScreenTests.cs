using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Profiles;
using Xunit;
using static DAORework.App.Tests.ShellScreenTests;

namespace DAORework.App.Tests;

/// <summary>The profile menu's <i>New profile…</i> and the sheet it opens in the window's middle (ADR-0066 §1 and §4, P2.11-07).</summary>
public sealed class NewProfileScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public NewProfileScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    public void Dispose() => _host.Dispose();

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
        var name = Assert.IsType<TextBox>(window.FocusManager?.GetFocusedElement());
        Assert.Equal(("Name", ProfileName.MaxLength), (ControlAutomationPeer.CreatePeerForElement(name).GetName(), name.MaxLength));
        Assert.Contains("sheet", card.Classes); // Its iron.
        var veil = Sheet(window).GetVisualDescendants().OfType<Border>().First();
        Assert.Equal((window.ClientSize, true), (veil.Bounds.Size, veil.Background is ISolidColorBrush { Color.A: > 0 })); // All of it dimmed.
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
        Click(window, window.FindControl<TabControl>("Pages")!.GetRealizedContainers().Last()); // Under the veil: nothing happens, and Escape still works.
        Assert.Equal(MainWindowViewModel.ModsPage, viewModel.SelectedPage);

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
    public async Task WithNoProfile_WelcomeMakesOne_AndTheHeaderLeavesItToWelcome()
    {
        var viewModel = _host.Resolve<MainWindowViewModel>();
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        var first = Named<Button>(window, "FirstProfileButton");
        Assert.False(first.IsVisible); // Not before the list has been read.
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        Settle(window);

        Assert.True(viewModel.Home.First.InWelcome);
        Assert.False(first.IsVisible); // Welcome's Find your game makes it (ADR-0072 §1)…
        Assert.False(Named<ComboBox>(window, "ProfileSelector").IsVisible);
        Assert.False(Named<TextBlock>(window, "ProfileLabel").IsVisible); // …so there's nothing to label.
        Screenshots.Save(window, "p2.11-07-no-profile");
        await viewModel.Home.First.FindYourGameCommand.ExecuteAsync(null);
        Settle(window);

        Assert.False(viewModel.Profiles.IsNaming); // Named for the player, as the mock's is.
        Assert.False(first.IsVisible);
        Assert.Equal("Default", Named<ComboBox>(window, "ProfileSelector").SelectedItem?.ToString());
        Assert.True(Named<TextBlock>(window, "ProfileLabel").IsVisible);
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
        var said = Named<TextBlock>(window, "NewProfileStatus");
        Assert.StartsWith("You already have a profile called Default. Give this one another name.", said.Text, StringComparison.Ordinal);
        Assert.Contains("Error", said.Classes);
        Assert.False(Named<TextBlock>(window, "ProfilesStatus").IsVisible);
        Screenshots.Save(window, "p2.11-07-name-taken");

        viewModel.Profiles.CancelNewProfileCommand.Execute(null);
        Assert.False(viewModel.Profiles.IsError);
        PickNew(window);
        Assert.Equal((string.Empty, string.Empty), (viewModel.Profiles.NewProfileName, viewModel.Profiles.StatusMessage)); // Asked afresh.
    }

    [AvaloniaFact]
    public async Task AfterASlowRefusal_TheKeyboardIsStillInTheSheet()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        PickNew(window);
        var ready = new TaskCompletionSource();
        viewModel.Profiles.BeforeWorkAsync = () => ready.Task;
        viewModel.Profiles.NewProfileName = "a/b";

        Click(window, Named<Button>(window, "CreateProfileButton")); // It can't be pressed again meanwhile, so it loses the focus.
        Settle(window);
        viewModel.Profiles.CancelNewProfileCommand.Execute(null);
        Assert.True(viewModel.Profiles.IsNaming); // Too late to cancel.
        ready.SetResult();
        await viewModel.Profiles.CreateProfileCommand.ExecutionTask!;
        Settle(window);

        Assert.True(viewModel.Profiles.IsError);
        Assert.True(Sheet(window).IsVisualAncestorOf(Assert.IsAssignableFrom<Visual>(window.FocusManager?.GetFocusedElement())));
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Assert.False(viewModel.Profiles.IsNaming);
    }

    [AvaloniaFact]
    public async Task WhileTheFirstProfilesGameIsChecked_AnothersSheetCanBeClosed()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var check = new TaskCompletionSource();
        viewModel.Diagnostics.BeforeWorkAsync = () => check.Task;
        viewModel.Profiles.Profiles.Clear(); // So the next is the first.
        viewModel.Profiles.NewProfileName = "First";
        var creating = viewModel.Profiles.CreateProfileCommand.ExecuteAsync(null);
        Assert.Same(creating, await Task.WhenAny(creating, Task.Delay(5000, TestContext.Current.CancellationToken))); // Not held by the check.
        Settle(window);

        PickNew(window);
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);

        Assert.False(viewModel.Profiles.IsNaming);
        check.SetResult();
        await viewModel.CheckingGame;
    }

    [AvaloniaTheory]
    [InlineData(PhysicalKey.Escape)]
    [InlineData(PhysicalKey.F4)]
    public async Task ALetterTypedInTheOpenMenu_IsNotAPick(PhysicalKey close)
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var menu = Named<ComboBox>(window, "ProfileSelector");
        menu.Focus();
        window.KeyPressQwerty(PhysicalKey.F4, RawInputModifiers.None);
        Settle(window);

        window.KeyTextInput("n");
        Settle(window);
        window.KeyPressQwerty(close, RawInputModifiers.None);
        Settle(window);

        Assert.False(menu.IsDropDownOpen);
        Assert.False(viewModel.Profiles.IsNaming);
        Assert.Equal(("Default", "Default"), (menu.SelectedItem?.ToString(), menu.SelectionBoxItem?.ToString()));
    }

    [AvaloniaFact]
    public async Task AProfileMadeElsewhereMeanwhile_IsKept()
    {
        var (_, viewModel) = await _scenario.OpenAsync();
        var path = Path.Combine(_host.ProfilesDirectory, "Steam.json");
        _host.FileSystem.File.Copy(Path.Combine(_host.ProfilesDirectory, "Default.json"), path);
        var before = _host.FileSystem.File.ReadAllText(path);

        viewModel.Profiles.NewProfileName = "Steam";
        await viewModel.Profiles.CreateProfileCommand.ExecuteAsync(null);

        Assert.True(viewModel.Profiles.IsError);
        Assert.Equal(before, _host.FileSystem.File.ReadAllText(path));
    }

    [AvaloniaFact]
    public void ASheetTallerThanTheWindow_Scrolls_AndGivesTheFocusBack()
    {
        var opener = new Button { Content = "Open" };
        var last = new Button { Content = "Apply", VerticalAlignment = Avalonia.Layout.VerticalAlignment.Bottom };
        var sheet = new AskSheet { IsVisible = false, Content = new Panel { Height = 900, Width = 200, Children = { last } } };
        var window = new Window { Width = 400, Height = 300, Content = new Panel { Children = { opener, sheet } } };
        window.Show();
        opener.Focus();

        (sheet.IsVisible, sheet.IsVisible, sheet.IsVisible) = (true, false, true); // Twice in one go, as two changes at once may.
        Settle(window);
        Assert.Same(last, window.FocusManager?.GetFocusedElement());
        var scroller = sheet.GetVisualDescendants().OfType<ScrollViewer>().Single();
        Assert.Equal(new Size(400, 300), scroller.Bounds.Size);
        scroller.ScrollToEnd();
        Settle(window);
        Assert.True(last.TranslatePoint(new Point(0, last.Bounds.Height), window)!.Value.Y <= 300);

        sheet.IsVisible = false;
        Settle(window);
        Assert.Same(opener, window.FocusManager?.GetFocusedElement());
        window.Close();
    }

    [AvaloniaFact]
    public void ASheetGivesTheFocusBack_OrToTheSheetUnderIt_WhenWhatOpenedItIsGone()
    {
        var (first, opener) = (new Button { Content = "First" }, new Button { Content = "Opener" });
        var over = new AskSheet { IsVisible = false, Content = new Button { Content = "Over" } };
        var under = new AskSheet { IsVisible = false, Content = new StackPanel { Children = { first, opener } } };
        var window = new Window { Width = 400, Height = 300, Content = new Panel { Children = { under, over } } };
        window.Show();
        under.IsVisible = true;
        Settle(window);
        opener.Focus();

        (opener.IsEnabled, opener.IsEnabled) = (false, true); // Pressed, and done at once.
        Settle(window);
        Assert.Same(opener, window.FocusManager?.GetFocusedElement());

        over.IsVisible = true;
        Settle(window);
        (opener.IsVisible, over.IsVisible) = (false, false);
        Settle(window);
        Assert.Same(first, window.FocusManager?.GetFocusedElement());
        window.Close();
    }

    private static void Click(Window window, Control control)
    {
        var at = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
    }
}
