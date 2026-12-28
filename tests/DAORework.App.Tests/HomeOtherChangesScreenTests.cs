using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Common;
using DAORework.Core.Mods;
using Xunit;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>
/// Home with a fix as the last change, with another profile chosen, and with the guide up (P2.11-08): what the review of
/// #394 found wrong, or found no test for.
/// </summary>
public sealed class HomeOtherChangesScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly HomeScenario _home;

    public HomeOtherChangesScreenTests()
    {
        _home = new HomeScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task AFix_IsTheLastChangeToo_AndIsUndoneFromHome()
    {
        var (window, viewModel) = await _home.OpenAsync();
        var fixes = viewModel.Fixes.Status;
        await viewModel.Fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);
        await viewModel.Fixes.Change.ApplyCommand.ExecuteAsync(null);
        await viewModel.CheckingGame;
        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        window.UpdateLayout();

        Assert.Equal("Turned on 4 GB patch", viewModel.Home.Last.Text);
        Assert.Equal("mark-shield-applied-barred-door", Shown<TintedMask>(window, "LastChangeDoor").Mark); // It has no mod to show.

        await PressAsync(window, "UndoLastButton", () => fixes.Question is not null);
        await PressAsync(window, "ConfirmQuestionButton", () => viewModel.Home.Last.IsUndone && !fixes.IsBusy);

        Assert.Equal("Undone: Turned on 4 GB patch", viewModel.Home.Last.Text);
        Assert.False(FixFixtures.LargeAddressAware(_host.FileSystem.File.ReadAllBytes(GamePaths.GameExecutable(AppTestHost.InstallDirectory))));
        Assert.Single(_home.Mods.DeployedHair()); // The mod's change is older and stays.
        await viewModel.CheckingGame;
    }

    [AvaloniaTheory]
    [InlineData("HeadlineButton", "Finish it")]
    [InlineData("HeadlineOtherButton", "Put it back")]
    public async Task AFixThatStopped_IsAskedAboutOnHome_AndNotTheMods(string button, string words)
    {
        var (window, viewModel) = await _home.OpenAsync();

        viewModel.Fixes.Status.ChangeUnfinished = true;

        Assert.Equal(HomeHeadlineKind.ChangeStopped, viewModel.Home.Card.Kind);
        Assert.False(viewModel.Home.Last.HasOne);
        await PressAsync(window, button, () => viewModel.Fixes.Status.Question is not null);
        Assert.Equal(words, Shown<Button>(window, "ConfirmQuestionButton").Content);
        Assert.Null(viewModel.ModsTab.Changes.Question);
    }

    [AvaloniaTheory]
    [InlineData(MainWindowViewModel.HistoryPage, "FinishButton", "Finish it")]
    [InlineData(MainWindowViewModel.HistoryPage, "RollBackInterruptedButton", "Put it back")]
    [InlineData(MainWindowViewModel.FixesPage, "FinishFixButton", "Finish it")]
    [InlineData(MainWindowViewModel.FixesPage, "RollBackFixButton", "Put it back")]
    public async Task OnItsOwnPage_AChangeThatStopped_IsAskedAboutFirstToo(int page, string button, string words)
    {
        var (window, viewModel) = await _home.OpenAsync();
        RecoverableChangesViewModel changes = page == MainWindowViewModel.FixesPage ? viewModel.Fixes.Status : viewModel.ModsTab.Changes;
        changes.ChangeUnfinished = true;
        viewModel.SelectedPage = page;

        await PressAsync(window, button, () => changes.Question is not null);

        Assert.Equal(words, Shown<Button>(window, "ConfirmQuestionButton").Content);
        Assert.True(changes.ChangeUnfinished);
        await PressAsync(window, "CancelQuestionButton");
        Assert.Same(Find<Button>(window, button), window.FocusManager!.GetFocusedElement());
    }

    [AvaloniaFact]
    public async Task UndoInHistory_GivesTheKeyboardBack_ToTheRowThatAsked()
    {
        var (window, viewModel) = await _home.OpenAsync();
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        window.UpdateLayout();
        var undo = Shown<ItemsControl>(window, "HistoryDays").GetVisualDescendants().OfType<Button>().First();

        await PressAsync(window, undo, () => viewModel.ModsTab.Changes.Question is not null);
        await PressAsync(window, "CancelQuestionButton");

        Assert.Same(undo, window.FocusManager!.GetFocusedElement());
    }

    /// <summary>Until the new profile had loaded, <i>Undo</i> took the old one's mods out of its folder.</summary>
    [AvaloniaFact]
    public async Task WhileAnotherProfileLoads_NothingOfTheLastOneIsShownOrUndone()
    {
        var (window, viewModel) = await _home.OpenAsync();
        var home = viewModel.Home;
        await home.Last.UndoCommand.ExecuteAsync(null);
        Assert.NotNull(viewModel.ModsTab.Changes.Question);
        viewModel.ModsTab.Changes.ChangeUnfinished = true; // The last profile's, with two ways out on the card.
        Assert.Equal(HomeHeadlineKind.ChangeStopped, home.Card.Kind);

        var loading = viewModel.SelectProfileAsync("Default", TestContext.Current.CancellationToken);
        window.UpdateLayout();

        Assert.False(loading.IsCompleted);
        Assert.Equal(HomeHeadlineKind.Checking, home.Card.Kind);
        Assert.False(home.Last.HasOne);
        Assert.Null(home.Last.Mod);
        Assert.False(home.ShowsFirstSteps);
        home.Last.UndoCommand.Execute(null);
        Assert.Null(home.Last.Asked);

        var again = viewModel.SelectProfileAsync("Default", TestContext.Current.CancellationToken);
        await Task.WhenAny(loading, again);
        Assert.Equal(loading.IsCompleted && again.IsCompleted, home.Last.HasOne); // Not before the last one chosen has loaded.
        await Task.WhenAll(loading, again);
        await viewModel.CheckingGame;

        Assert.Null(viewModel.ModsTab.Changes.Question); // It was about the profile before.
        Assert.Equal("Turned on Hair Pack", home.Last.Text);
        Assert.Equal(HomeHeadlineKind.Ready, home.Card.Kind);
    }

    /// <summary>The guide's card stood over the two ways out, and over what Home says for a moment.</summary>
    [AvaloniaFact]
    public async Task TurningAModOn_ThatStopsPartWay_IsOnHomeAtOnce()
    {
        var (_, viewModel) = await _home.OpenAsync(turnedOn: false);
        var activation = viewModel.ModsTab.Activation;
        await activation.ActivateCommand.ExecuteAsync(viewModel.Library.Mods.Single());
        foreach (var copy in _host.FileSystem.AllFiles.Where(f => f.Contains(viewModel.Library.Mods.Single().Id, StringComparison.Ordinal) && f.EndsWith(".dds", StringComparison.Ordinal)).ToList())
        {
            _host.FileSystem.File.Delete(copy); // Gone from the Library since it was planned.
        }

        await activation.ApplyCommand.ExecuteAsync(null);

        Assert.StartsWith("The change did not complete", activation.StatusMessage, StringComparison.Ordinal);
        Assert.True(activation.IsError);
        Assert.True(viewModel.ModsTab.Changes.ChangeUnfinished);
        Assert.Equal(HomeHeadlineKind.ChangeStopped, viewModel.Home.Card.Kind);
    }

    [AvaloniaFact]
    public async Task TheGuide_MakesWay_ForAChangeThatStopped_AndForAMoment()
    {
        var (window, viewModel) = await _home.OpenAsync(turnedOn: false, skipGuide: false);
        var home = viewModel.Home;
        Assert.True(Find<GuideCard>(window, "Guide").IsEffectivelyVisible);

        viewModel.ModsTab.Changes.ChangeUnfinished = true;
        window.UpdateLayout();
        Assert.False(Find<GuideCard>(window, "Guide").IsEffectivelyVisible);
        Assert.True(Shown<Button>(window, "HeadlineOtherButton").IsEffectivelyVisible);

        viewModel.ModsTab.Changes.ChangeUnfinished = false;
        window.UpdateLayout();
        Assert.True(Find<GuideCard>(window, "Guide").IsEffectivelyVisible);

        home.Moment.CardStays = TimeSpan.FromMinutes(1);
        _ = home.Moment.StartAsync();
        window.UpdateLayout();
        Assert.Equal("Starting your game", Shown<TextBlock>(window, "HeadlineTitle").Text);
    }
}
