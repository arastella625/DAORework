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
using DAORework.Core.Common;
using DAORework.Core.Mods;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>
/// <i>Last change</i> on Home (ADR-0066 §2, P2.11-08): the mod it was about, <i>Undo</i> asked on a sheet right there, the bar
/// that lifts off the doors, and the two ways out of a change that stopped.
/// </summary>
public sealed class LastChangeScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public LastChangeScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task TheLastChange_ShowsItsMod_AndUndoAsksOnHome_ThenSaysSo()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel) = await OpenHomeAsync();
        var last = viewModel.Home.Last;

        Assert.Equal("Turned on Hair Pack", last.Text);
        Assert.Equal("Hair Pack", last.Mod?.Title);
        Assert.True(Find<Card>(window, "Headline").Bounds.Right < window.Width * 2 / 3); // Beside the headline.
        Assert.True(IsSunlit(window)); // Ready to play.
        Assert.True(Find<TintedMask>(window, "LastChangeCrest").IsEffectivelyVisible); // It came with no picture.
        Assert.False(Find<TintedMask>(window, "LastChangeDoor").IsEffectivelyVisible);

        Press(window, "UndoLastButton");

        Assert.Equal(MainWindowViewModel.HomePage, viewModel.SelectedPage); // Asked here, not in History.
        Assert.StartsWith("Undo back to before “Turned on Hair Pack”?", Shown<TextBlock>(window, "QuestionText").Text, StringComparison.Ordinal);
        Assert.Same(Shown<Button>(window, "ConfirmQuestionButton"), window.FocusManager!.GetFocusedElement());
        Assert.Single(_scenario.DeployedHair()); // Nothing is undone until it's confirmed.
        Screenshots.Save(window, "p2.11-08-undo-asked");

        await viewModel.ModsTab.Changes.Question!.Confirm.ExecuteAsync(null);
        await viewModel.CheckingGame;
        window.UpdateLayout();

        Assert.Empty(_scenario.DeployedHair());
        Assert.Null(viewModel.ModsTab.Changes.Question);
        Assert.Equal("Undone: Turned on Hair Pack", last.Text);
        Assert.True(last.IsUndone);
        var door = Find<TintedMask>(window, "LastChangeDoor");
        Assert.True(door.IsEffectivelyVisible);
        Assert.Equal("mark-shield-applying-doors-shut", door.Mark);
        Assert.NotNull(door.Player.Strip); // The bar is lifting off.
        Assert.False(Find<Button>(window, "UndoLastButton").IsEffectivelyVisible);
        Assert.False(IsSunlit(window)); // All off is fine, but no celebration.
        Assert.Equal(HomeHeadlineKind.ReadyWithoutMods, viewModel.Home.Card.Kind);
        Assert.Contains("put back", Find<TextBlock>(window, "AskedStatus").Text, StringComparison.Ordinal);
        Screenshots.Save(window, "p2.11-08-undone");

        Press(window, "SeeHistoryButton");
        Assert.Equal(MainWindowViewModel.HistoryPage, viewModel.SelectedPage);
    }

    [AvaloniaFact]
    public async Task Undone_StaysSaid_UntilANewerChange_OrAnotherProfile()
    {
        var (_, viewModel) = await OpenHomeAsync();
        var last = viewModel.Home.Last;
        await UndoAsync(viewModel);
        Assert.True(last.IsUndone);
        await viewModel.ModsTab.Changes.RefreshAsync(TestContext.Current.CancellationToken); // As any other panel's change has it read again.
        Assert.True(last.IsUndone);

        await _scenario.ActivateHairPackAsync(viewModel);

        Assert.Equal("Turned on Hair Pack", last.Text);
        Assert.False(last.IsUndone);
        Assert.Null(last.Asked); // What came of the undo isn't about this one.

        await UndoAsync(viewModel);
        Assert.True(last.IsUndone);
        await viewModel.SelectProfileAsync("Default", TestContext.Current.CancellationToken);
        Assert.False(last.IsUndone);
        Assert.Null(last.Asked);
    }

    [AvaloniaFact]
    public async Task KeepIt_AndEscape_UndoNothing()
    {
        var (window, viewModel) = await OpenHomeAsync();

        Press(window, "UndoLastButton");
        Press(window, "CancelQuestionButton");
        Assert.Null(viewModel.ModsTab.Changes.Question);
        Assert.Equal("Nothing was changed.", Find<TextBlock>(window, "AskedStatus").Text);

        Press(window, "UndoLastButton");
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Assert.Null(viewModel.ModsTab.Changes.Question);
        Assert.False(viewModel.Home.Last.IsUndone);
        Assert.Single(_scenario.DeployedHair());
    }

    [AvaloniaTheory]
    [InlineData("HeadlineButton", "Finish it")]
    [InlineData("HeadlineOtherButton", "Put it back")]
    public async Task AChangeThatStopped_HasTwoWaysOut_EachAskedFirst(string button, string words)
    {
        var (window, viewModel) = await OpenHomeAsync(turnedOn: false);
        await _scenario.InterruptActivationAsync(viewModel);
        window.UpdateLayout();
        var home = viewModel.Home;

        Assert.Equal("A change stopped", home.Card.Title);
        Assert.False(home.Last.HasOne); // Nothing else to undo until it's settled,
        Assert.True(Find<Card>(window, "Headline").Bounds.Width > window.Width * 0.85); // so the headline has the row.
        Assert.Equal("mark-shield-needs-a-look-nail", Find<TintedMask>(window, "HeadlineMark").Mark);
        Assert.Equal(words, Shown<Button>(window, button).Content);
        Assert.False(Find<ItemsControl>(window, "FirstSteps").IsEffectivelyVisible);
        Screenshots.Save(window, "p2.11-08-stopped");

        Press(window, button);

        Assert.Equal(words, viewModel.ModsTab.Changes.Question?.Button);
        Assert.True(viewModel.ModsTab.Changes.ChangeUnfinished); // Only asked so far.

        await viewModel.ModsTab.Changes.Question!.Confirm.ExecuteAsync(null);
        await viewModel.CheckingGame;

        Assert.False(viewModel.ModsTab.Changes.ChangeUnfinished);
        Assert.True(home.Last.HasOne);
        Assert.NotEqual(HomeHeadlineKind.ChangeStopped, home.Card.Kind);
        window.UpdateLayout();
        Assert.Equal(home.NextMove!.FirstSteps.Count > 0, Find<ItemsControl>(window, "FirstSteps").IsEffectivelyVisible);
        Assert.Equal(button == "HeadlineButton" ? 1 : 0, _scenario.DeployedHair().Count);
        Assert.Equal(button == "HeadlineOtherButton", home.Last.IsUndone);
    }

    [AvaloniaFact]
    public async Task AnUndoThatFails_SaysSoOnHome()
    {
        var (window, viewModel) = await OpenHomeAsync();
        Press(window, "UndoLastButton");
        foreach (var backup in _host.FileSystem.AllFiles.Where(file => Path.GetFileName(file) == "manifest.json").ToList())
        {
            _host.FileSystem.File.Delete(backup);
        }

        await viewModel.ModsTab.Changes.Question!.Confirm.ExecuteAsync(null);
        window.UpdateLayout();

        Assert.StartsWith("Couldn't undo it", Shown<TextBlock>(window, "AskedStatus").Text, StringComparison.Ordinal);
        Assert.Contains("Error", Find<TextBlock>(window, "AskedStatus").Classes);
        Assert.False(viewModel.Home.Last.IsUndone);
    }

    [AvaloniaFact]
    public async Task WhileTheGameIsChecked_TheHourglassAndTheBandShow_InTheMarksPlace()
    {
        var (window, viewModel) = await OpenHomeAsync();
        var (emblem, band) = (Find<KitDrawing>(window, "CheckingEmblem"), Find<ProgressBar>(window, "CheckingProgress"));
        Assert.False(emblem.IsEffectivelyVisible || band.IsEffectivelyVisible);

        await viewModel.SelectProfileAsync("Default", TestContext.Current.CancellationToken);
        window.UpdateLayout();

        Assert.Equal(HomeHeadlineKind.Checking, viewModel.Home.Card.Kind);
        Assert.True(emblem.IsEffectivelyVisible && band.IsEffectivelyVisible);
        Assert.Null(Find<TintedMask>(window, "HeadlineMark").Mark);
        Assert.InRange(band.Bounds.Width, 360, 361); // Rounded to whole pixels.
        Assert.Equal(Find<TextBlock>(window, "HeadlineTitle").TranslatePoint(default, window)!.Value.X, band.TranslatePoint(default, window)!.Value.X);
        await viewModel.CheckingGame;
    }

    private static bool IsSunlit(Window window) =>
        Find<Card>(window, "Headline").GetVisualDescendants().OfType<Sunburst>().Any(burst => burst.IsEffectivelyVisible);

    private static async Task UndoAsync(MainWindowViewModel viewModel)
    {
        await viewModel.Home.Last.UndoCommand.ExecuteAsync(null);
        await viewModel.ModsTab.Changes.Question!.Confirm.ExecuteAsync(null);
        await viewModel.CheckingGame;
    }

    private static T Find<T>(Window window, string name)
        where T : Control =>
        window.GetVisualDescendants().OfType<T>().Single(control => control.Name == name);

    // The window has a sheet each for mods and fixes, and only the one that asks shows.
    private static T Shown<T>(Window window, string name)
        where T : Control =>
        window.GetVisualDescendants().OfType<T>().Single(control => control.Name == name && control.IsEffectivelyVisible);

    private static void Press(Window window, string name)
    {
        window.UpdateLayout();
        Shown<Button>(window, name).Focus();
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenHomeAsync(bool turnedOn = true)
    {
        _host.SeedRealisticInstall();
        _host.FileSystem.Directory.Delete(GamePaths.OverrideDirectory(_scenario.DocumentsDirectory), recursive: true); // Nothing to take over first.
        var (window, viewModel) = await _scenario.OpenAsync(seedInstall: false);
        await _scenario.ImportHairPackAsync(viewModel);
        if (turnedOn)
        {
            await _scenario.ActivateHairPackAsync(viewModel);
        }

        await viewModel.CheckingGame;
        await viewModel.Home.Guide.SkipCommand.ExecuteAsync(null);
        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        window.UpdateLayout();
        return (window, viewModel);
    }
}
