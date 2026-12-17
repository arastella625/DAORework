using Avalonia;
using Avalonia.Automation.Peers;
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

/// <summary>Mods' sheets while a change is made, and where the keyboard is after it (P2.11-09, ADR-0066 §3 and §4).</summary>
public sealed class ModsWhileWorkingScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task WhileAChangeIsMade_AModsSheetIsOff_SaysSo_AndComesBack()
    {
        var (window, viewModel) = await OpenAsync();
        var (about, activation) = (viewModel.Library.About, viewModel.ModsTab.Activation);
        about.OpenCommand.Execute(viewModel.Library.Mods.Single(m => m.Title == "Better Lashes"));
        about.ShowsDetails = true;
        Settle(window);
        await PressAsync(window, "AboutTurnOn", () => activation.Preview.Title is not null && !activation.IsBusy);
        var before = activation.Change.BeforeWorkAsync;
        var hold = new TaskCompletionSource();
        activation.Change.BeforeWorkAsync = () => hold.Task; // A big one takes minutes.

        await PressAsync(window, "ApplyPlanButton", () => activation.Change.IsRunning);

        Assert.DoesNotContain(Find<Card>(window, "AboutSheet").GetVisualDescendants().OfType<Button>(), button => button.IsEffectivelyEnabled);
        Assert.False(window.GetVisualDescendants().OfType<PreviewSheet>().Single().IsEffectivelyEnabled);
        Assert.Contains(Shown<StackPanel>(window, "AboutChange").Children.OfType<TextBlock>(), line => line.Text == "Turn on Better Lashes");

        activation.Change.BeforeWorkAsync = before;
        hold.SetResult();
        await UntilAsync(() => !activation.IsBusy);
        Settle(window);
        Assert.True(about.Mod!.IsActive);
        Assert.False(Find<StackPanel>(window, "AboutChange").IsVisible);
        Assert.Equal("AboutSheet", Focused(window).FindAncestorOfType<Card>()?.Name);
    }

    [AvaloniaFact]
    public async Task AModThatLeavesTheList_LeavesTheKeyboardOnTheOneInItsPlace()
    {
        var (window, viewModel) = await OpenAsync();
        var (about, activation, filter) = (viewModel.Library.About, viewModel.ModsTab.Activation, viewModel.ModsTab.Filter);
        filter.ShowOnlyCommand.Execute(ModShowFilter.Off);
        Settle(window);
        var mod = filter.VisibleMods.Single(m => m.Title == "Better Lashes");
        var place = filter.VisibleMods.IndexOf(mod);
        about.OpenCommand.Execute(mod);
        Settle(window);

        await PressAsync(window, "AboutTurnOn", () => activation.Preview.Title is not null && !activation.IsBusy);
        await PressAsync(window, "ApplyPlanButton", () => about.Mod!.IsActive && !activation.IsBusy);
        Settle(window);
        Assert.DoesNotContain(filter.VisibleMods, m => m.Id == mod.Id);
        Press(window, PhysicalKey.Escape);

        Assert.False(about.IsOpen);
        Assert.Same(filter.VisibleMods[place], Focused(window).DataContext);
    }

    [AvaloniaFact]
    public async Task TurnedOnFromItsRow_OrRemoved_TheKeyboardIsStillInTheList()
    {
        var (window, viewModel) = await OpenAsync();
        var (about, activation, remove) = (viewModel.Library.About, viewModel.ModsTab.Activation, viewModel.ModsTab.RemoveMod);
        viewModel.ModsTab.Filter.SearchText = "Better Lashes";
        Settle(window);
        var turnOn = window.GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains("switch") && b.IsEffectivelyVisible && b.DataContext is LibraryModRow);

        await PressAsync(window, turnOn, () => activation.Preview.Title is not null && !activation.IsBusy);
        await PressAsync(window, "ApplyPlanButton", () => viewModel.Library.Mods.Single(m => m.Title == "Better Lashes").IsActive && !activation.IsBusy);
        Settle(window);
        Assert.Equal("Better Lashes", Assert.IsType<LibraryModRow>(Focused(window).DataContext).Title);

        viewModel.ModsTab.Filter.SearchText = string.Empty;
        about.OpenCommand.Execute(viewModel.Library.Mods.Single(m => m.Title == "BDM"));
        about.ShowsDetails = true;
        Settle(window);
        await PressAsync(window, "RemoveFromLibraryButton", () => remove.Preview.Title is not null && !remove.IsBusy);
        await PressAsync(window, "RemoveModButton", () => !remove.IsBusy && !about.IsOpen);
        Settle(window);
        Assert.IsType<LibraryModRow>(Focused(window).DataContext);
    }

    [AvaloniaFact]
    public async Task TheLibraryReadAgain_LeavesTheKeyboardOnTheSameMod()
    {
        var (window, viewModel) = await OpenAsync();
        var name = window.GetVisualDescendants().OfType<Button>().Last(b => b.Name == "ModDetails");
        var mod = (LibraryModRow)name.DataContext!; // A row has its mod.
        name.Focus();

        await viewModel.Library.LoadAsync(TestContext.Current.CancellationToken);
        Settle(window);

        Assert.Equal((mod.Id, "ModDetails"), ((Focused(window).DataContext as LibraryModRow)?.Id, Focused(window).Name));
    }

    [AvaloniaFact]
    public async Task AModWithALongName_LeavesCancelOnThePreview()
    {
        var (window, viewModel) = await OpenAsync();
        var activation = viewModel.ModsTab.Activation;
        await activation.ActivateCommand.ExecuteAsync(viewModel.Library.Mods.Single(m => m.Title == "Better Lashes"));
        activation.LeaveOutLabel = "Leave out Tucked Hair - Human Female and Elf Female - Conversion of the Awakening hairstyles";
        activation.CanLeaveOut = true;
        Settle(window);

        var card = Shown<Card>(window, "PlanPreview");
        foreach (var name in new[] { "LeaveOutButton", "CancelPlanButton" })
        {
            var button = Shown<Button>(window, name);
            Assert.True(new Rect(card.Bounds.Size).Contains(new Rect(button.TranslatePoint(default, card)!.Value, button.Bounds.Size)), name); // Both are in the window.
        }
    }

    [AvaloniaFact]
    public async Task AModsSheet_HearsEveryOneThatSpeaks_AndEachTime()
    {
        var (window, viewModel) = await OpenAsync();
        var (tab, about) = (viewModel.ModsTab, viewModel.Library.About);
        about.OpenCommand.Execute(tab.Filter.VisibleMods[3]);
        foreach (var speaker in new PageViewModel[] { tab.Activation, tab.Programs, tab.KeepCopy, tab.RemoveMod, tab.ModPage })
        {
            speaker.StatusMessage = $"From {speaker.GetType().Name}";
            Assert.Equal(speaker.StatusMessage, tab.Said.Text);
        }

        about.ShowsDetails = true;
        tab.ModPage.OpenCommand.Execute("http://not-safe.example");
        var why = tab.Said.Text;
        about.NextCommand.Execute(null);
        Assert.Empty(tab.Said.Text);
        Assert.False(about.ShowsDetails);
        tab.ModPage.OpenCommand.Execute("http://not-safe.example");
        Settle(window);
        Assert.Equal(why, Shown<TextBlock>(window, "AboutStatus").Text); // The same words, but of another mod.
        Assert.Contains("Error", Shown<TextBlock>(window, "AboutStatus").Classes);
    }

    [AvaloniaFact]
    public async Task AModsSheet_AndAPreview_AreNamedAfterWhatTheyAreFor()
    {
        var (window, viewModel) = await OpenAsync();
        viewModel.Library.About.OpenCommand.Execute(viewModel.Library.Mods.Single(m => m.Title == "Better Lashes"));
        await viewModel.ModsTab.Activation.ActivateCommand.ExecuteAsync(viewModel.Library.About.Mod);
        Settle(window);

        Assert.Equal("Better Lashes", ControlAutomationPeer.CreatePeerForElement(Shown<Card>(window, "AboutSheet")).GetName());
        Assert.Equal("Turn on Better Lashes", ControlAutomationPeer.CreatePeerForElement(Shown<Card>(window, "PlanPreview")).GetName());
    }

    private static Control Focused(Window window) => Assert.IsAssignableFrom<Control>(window.FocusManager?.GetFocusedElement());

    private static void Press(Window window, PhysicalKey key)
    {
        window.KeyPressQwerty(key, RawInputModifiers.None);
        window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Settle(window);
    }

    private static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenAsync()
    {
        var (window, viewModel) = await new RealScaleScenario(_host).OpenAsync();
        await viewModel.CheckingGame;
        viewModel.SelectedPage = MainWindowViewModel.ModsPage;
        Settle(window);
        return (window, viewModel);
    }
}
