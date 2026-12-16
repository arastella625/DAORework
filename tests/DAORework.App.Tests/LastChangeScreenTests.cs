using System.IO.Abstractions.TestingHelpers;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.ViewModels;
using DAORework.Core.Mods;
using Xunit;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>
/// <i>Last change</i> on Home (ADR-0066 §2, P2.11-08): the mod it was about, <i>Undo</i> asked on a sheet right there, the bar
/// that lifts off the doors, and the two ways out of a change that stopped.
/// </summary>
public sealed class LastChangeScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly HomeScenario _home;

    public LastChangeScreenTests()
    {
        _home = new HomeScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task TheLastChange_ShowsItsMod_AndUndoAsksOnHome_ThenSaysSo()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel) = await _home.OpenAsync();
        var last = viewModel.Home.Last;

        Assert.Equal("Turned on Hair Pack", last.Text);
        Assert.Equal("Hair Pack", last.Mod?.Title);
        Assert.True(Find<Card>(window, "Headline").Bounds.Right < window.Width * 2 / 3); // Beside the headline.
        Assert.True(IsSunlit(window)); // Ready to play.
        Assert.True(Find<TintedMask>(window, "LastChangeCrest").IsEffectivelyVisible); // It came with no picture.
        Assert.False(Find<TintedMask>(window, "LastChangeDoor").IsEffectivelyVisible);

        await PressAsync(window, "UndoLastButton", () => viewModel.ModsTab.Changes.Question is not null);

        Assert.Equal(MainWindowViewModel.HomePage, viewModel.SelectedPage); // Asked here, not in History.
        Assert.StartsWith("Undo back to before “Turned on Hair Pack”?", Shown<TextBlock>(window, "QuestionText").Text, StringComparison.Ordinal);
        Assert.Same(Shown<Button>(window, "ConfirmQuestionButton"), window.FocusManager!.GetFocusedElement());
        Assert.Single(_home.Mods.DeployedHair()); // Nothing is undone until it's confirmed.
        Screenshots.Save(window, "p2.11-08-undo-asked");

        await viewModel.ModsTab.Changes.Question!.Confirm.ExecuteAsync(null);
        await viewModel.CheckingGame;
        window.UpdateLayout();

        Assert.Empty(_home.Mods.DeployedHair());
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

        await PressAsync(window, "SeeHistoryButton");
        Assert.Equal(MainWindowViewModel.HistoryPage, viewModel.SelectedPage);
    }

    [AvaloniaFact]
    public async Task Undone_StaysSaid_UntilANewerChange_OrAnotherProfile()
    {
        var (_, viewModel) = await _home.OpenAsync();
        var last = viewModel.Home.Last;
        await UndoAsync(viewModel);
        Assert.True(last.IsUndone);
        await viewModel.ModsTab.Changes.RefreshAsync(TestContext.Current.CancellationToken); // As any other panel's change has it read again.
        Assert.True(last.IsUndone);

        await _home.Mods.ActivateHairPackAsync(viewModel);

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
        var (window, viewModel) = await _home.OpenAsync();

        await PressAsync(window, "UndoLastButton", () => viewModel.ModsTab.Changes.Question is not null);
        await PressAsync(window, "CancelQuestionButton");
        Assert.Same(Find<Button>(window, "UndoLastButton"), window.FocusManager!.GetFocusedElement()); // Back where it was.
        Assert.Null(viewModel.ModsTab.Changes.Question);
        Assert.Equal("Nothing was changed.", Find<TextBlock>(window, "AskedStatus").Text);

        await PressAsync(window, "UndoLastButton", () => viewModel.ModsTab.Changes.Question is not null);
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Assert.Null(viewModel.ModsTab.Changes.Question);
        Assert.Same(Find<Button>(window, "UndoLastButton"), window.FocusManager!.GetFocusedElement());
        Assert.False(viewModel.Home.Last.IsUndone);
        Assert.Single(_home.Mods.DeployedHair());
    }

    [AvaloniaTheory]
    [InlineData("HeadlineButton", "Finish it")]
    [InlineData("HeadlineOtherButton", "Put it back")]
    public async Task AChangeThatStopped_HasTwoWaysOut_EachAskedFirst(string button, string words)
    {
        var (window, viewModel) = await _home.OpenAsync(turnedOn: false);
        await _home.Mods.InterruptActivationAsync(viewModel);
        window.UpdateLayout();
        var home = viewModel.Home;

        Assert.Equal("A change stopped", home.Card.Title);
        Assert.False(home.Last.HasOne); // Nothing else to undo until it's settled,
        Assert.True(Find<Card>(window, "Headline").Bounds.Width > window.Width * 0.85); // so the headline has the row.
        Assert.Equal("mark-shield-needs-a-look-nail", Find<TintedMask>(window, "HeadlineMark").Mark);
        Assert.Equal(words, Shown<Button>(window, button).Content);
        Assert.False(Find<ItemsControl>(window, "FirstSteps").IsEffectivelyVisible);
        Screenshots.Save(window, "p2.11-08-stopped");

        await PressAsync(window, button);

        Assert.Equal(words, viewModel.ModsTab.Changes.Question?.Button);
        Assert.True(viewModel.ModsTab.Changes.ChangeUnfinished); // Only asked so far.

        home.Moment.CardStays = TimeSpan.FromMinutes(1);
        await viewModel.ModsTab.Changes.Question!.Confirm.ExecuteAsync(null);
        await viewModel.CheckingGame;

        Assert.Equal(button == "HeadlineButton" ? HomeHeadlineKind.Done : null, home.Moment.Card?.Kind);
        Assert.False(viewModel.ModsTab.Changes.ChangeUnfinished);
        Assert.True(home.Last.HasOne);
        Assert.NotEqual(HomeHeadlineKind.ChangeStopped, home.Card.Kind);
        Assert.Equal(button == "HeadlineButton" ? 1 : 0, _home.Mods.DeployedHair().Count);
        Assert.Equal(button == "HeadlineOtherButton", home.Last.IsUndone);
    }

    /// <summary>Found by the review of #394: with an older change in the other list, reading the lists again wiped the error away.</summary>
    [AvaloniaFact]
    public async Task AnUndoThatFails_SaysSoOnHome()
    {
        var (window, viewModel) = await _home.OpenAsync();
        await viewModel.Fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);
        await viewModel.Fixes.Change.ApplyCommand.ExecuteAsync(null);
        await viewModel.ModsTab.Activation.DeactivateCommand.ExecuteAsync(viewModel.Library.Mods.Single());
        await viewModel.ModsTab.Activation.ApplyCommand.ExecuteAsync(null);
        await viewModel.CheckingGame;
        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        Assert.Equal("Turned off Hair Pack", viewModel.Home.Last.Text);
        await PressAsync(window, "UndoLastButton", () => viewModel.ModsTab.Changes.Question is not null);
        foreach (var backup in _host.FileSystem.AllFiles.Where(file => file.EndsWith("hair_pack.dds", StringComparison.Ordinal)).ToList())
        {
            _host.FileSystem.File.Delete(backup); // As when it was taken out of the Library meanwhile.
        }

        await viewModel.ModsTab.Changes.Question!.Confirm.ExecuteAsync(null);
        await viewModel.CheckingGame;
        window.UpdateLayout();

        Assert.StartsWith("Couldn't undo it", Shown<TextBlock>(window, "AskedStatus").Text, StringComparison.Ordinal);
        Assert.Contains("Error", Find<TextBlock>(window, "AskedStatus").Classes);
        Assert.False(viewModel.Home.Last.IsUndone);
    }

    [AvaloniaFact]
    public async Task ItsModsOwnPicture_StandsInForTheCrest()
    {
        var (window, viewModel) = await _home.OpenAsync();
        using var picture = new WriteableBitmap(new PixelSize(8, 8), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);

        viewModel.Home.Last.Mod!.Picture = picture;
        window.UpdateLayout();

        Assert.True(Find<Border>(window, "LastChangePicture").IsEffectivelyVisible);
        Assert.False(Find<TintedMask>(window, "LastChangeCrest").IsEffectivelyVisible);
        viewModel.Home.Last.Mod.Picture = null;
    }

    [AvaloniaFact]
    public async Task Undone_StaysSaid_WithAnOlderChangeLeft()
    {
        var (_, viewModel) = await _home.OpenAsync();
        await _home.Mods.ImportAsync(viewModel, MockUnixSupport.Path(@"C:\Users\Me\Downloads\Red Boots.zip"), ("red_boots.dds", "DDS boots"));
        await _home.Mods.ActivateAsync(viewModel, "Red Boots");

        await UndoAsync(viewModel);
        await viewModel.ModsTab.Changes.RefreshAsync(TestContext.Current.CancellationToken);

        Assert.Equal("Undone: Turned on Red Boots", viewModel.Home.Last.Text);
        Assert.Single(viewModel.ModsTab.Changes.Backups); // Hair Pack's still stands.
    }

    [AvaloniaFact]
    public async Task WhileTheGameIsChecked_TheHourglassAndTheBandShow_InTheMarksPlace()
    {
        var (window, viewModel) = await _home.OpenAsync();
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
}
