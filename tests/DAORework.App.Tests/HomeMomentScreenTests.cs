using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Mods;
using Xunit;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>
/// What Home says for a moment (ADR-0066 §2, P2.11-08): while a change is made, once it's in, and as the game starts, when
/// the doors open over the whole window unless pictures don't move.
/// </summary>
public sealed class HomeMomentScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public HomeMomentScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.

    public void Dispose()
    {
        Switcher.Apply(AppThemes.Default);
        _host.Dispose();
    }

    [AvaloniaFact]
    public async Task AChange_ShutsTheDoors_ThenBarsThem_ThenTheHeadlineIsBack()
    {
        var (_, viewModel) = await OpenHomeAsync();
        await _scenario.ImportHairPackAsync(viewModel);
        var said = new List<HomeHeadlineKind>();
        viewModel.Home.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(HomeViewModel.Card))
            {
                said.Add(viewModel.Home.Card.Kind);
            }
        };
        viewModel.Home.Moment.CardStays = TimeSpan.FromMilliseconds(400);

        await _scenario.ActivateHairPackAsync(viewModel);
        await viewModel.CheckingGame;
        await UntilAsync(() => viewModel.Home.Moment.Card is null);

        var made = said.IndexOf(HomeHeadlineKind.MakingChanges);
        Assert.True(made >= 0, "The card never said that a change was being made.");
        Assert.Equal(HomeHeadlineKind.Done, said[made + 1]); // At once, with no other headline between.
        Assert.Equal(HomeHeadlineKind.OneThingFirst, viewModel.Home.Card.Kind);
    }

    [AvaloniaFact]
    public async Task AnUndo_ThatPutsNothingIn_DoesntSayDone()
    {
        var (_, viewModel) = await OpenHomeAsync();
        await _scenario.ImportHairPackAsync(viewModel);
        await _scenario.ActivateHairPackAsync(viewModel);
        viewModel.Home.Moment.CardStays = TimeSpan.FromMinutes(1);

        await viewModel.Home.Last.UndoCommand.ExecuteAsync(null);
        await viewModel.ModsTab.Changes.Question!.Confirm.ExecuteAsync(null);

        Assert.True(viewModel.Home.Last.IsUndone);
        Assert.Null(viewModel.Home.Moment.Card);
    }

    [AvaloniaFact]
    public async Task Play_FillsTheWindow_AndAKeySkipsToTheCard_WithoutPressingWhatIsUnder()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel) = await OpenHomeAsync();
        viewModel.SelectedPage = MainWindowViewModel.ModsPage; // Pressed from any page.
        viewModel.Home.Moment.WindowStays = viewModel.Home.Moment.CardStays = TimeSpan.FromMinutes(1);

        await viewModel.Launch.LaunchCommand.ExecuteAsync(null);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        Assert.Equal(MainWindowViewModel.HomePage, viewModel.SelectedPage);
        var moment = window.GetVisualDescendants().OfType<PlayMoment>().Single();
        Assert.Equal(window.ClientSize, moment.Bounds.Size);
        var doors = Doors(window);
        Assert.Equal(256, doors.Source!.PixelSize.Width); // Shown larger than it was drawn, so from the copy twice its size.
        Assert.NotNull(doors.Player.Strip);
        while (doors.Player.Strip is not null)
        {
            doors.Player.Step();
        }

        Screenshots.Save(window, "p2.11-08-play");
        Assert.Same(moment, ((Visual)window.InputHitTest(new Point(40, 40))!).FindAncestorOfType<PlayMoment>(includeSelf: true)); // Nothing under it can be pressed.
        window.GetVisualDescendants().OfType<TabItem>().First().Focus();

        window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.Null(viewModel.Home.Moment.Filling);
        Assert.Equal(MainWindowViewModel.HomePage, viewModel.SelectedPage); // The arrow would have gone to Mods.
        Assert.Equal("Starting your game", viewModel.Home.Card.Title);
        Assert.Empty(window.GetVisualDescendants().OfType<PlayMoment>());
    }

    [AvaloniaFact]
    public async Task Play_AgainStartsWithItsDoorsShut_AndAClickSkipsIt()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel) = await OpenHomeAsync();
        viewModel.Home.Moment.WindowStays = viewModel.Home.Moment.CardStays = TimeSpan.FromMinutes(1);

        for (var game = 0; game < 2; game++)
        {
            await viewModel.Launch.LaunchCommand.ExecuteAsync(null);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Assert.NotNull(Doors(window).Player.Strip);

            var mods = window.GetVisualDescendants().OfType<TabItem>().ElementAt(1);
            var under = mods.TranslatePoint(new Point(20, 20), window)!.Value;
            window.MouseDown(under, MouseButton.Left);
            window.MouseUp(under, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(viewModel.Home.Moment.Filling);
            Assert.Equal(MainWindowViewModel.HomePage, viewModel.SelectedPage); // Not the tab under the doors.
        }
    }

    [AvaloniaFact]
    public async Task Play_LeftAlone_EndsByItself_OnTheCard_ThenTheHeadline()
    {
        _host.Animations.AreOn = true;
        var (_, viewModel) = await OpenHomeAsync();
        var moment = viewModel.Home.Moment;
        (moment.WindowStays, moment.CardStays) = (TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(200));

        await viewModel.Launch.LaunchCommand.ExecuteAsync(null);
        await UntilAsync(() => moment.Filling is null);
        Assert.Equal("Starting your game", viewModel.Home.Card.Title);
        await UntilAsync(() => moment.Card is null);
        Assert.Equal("One thing first", viewModel.Home.Card.Title);
    }

    [AvaloniaFact]
    public async Task AnotherWindowInFront_SkipsIt_AndItDoesntComeBack()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel) = await OpenHomeAsync();
        var moment = viewModel.Home.Moment;
        (moment.WindowStays, moment.CardStays) = (TimeSpan.FromMilliseconds(300), TimeSpan.FromMilliseconds(20));
        await viewModel.Launch.LaunchCommand.ExecuteAsync(null);
        Assert.NotNull(moment.Filling);

        FromWindows(window, "Deactivated");
        Assert.Null(moment.Filling);
        await UntilAsync(() => moment.Card is null);

        var said = 0;
        moment.PropertyChanged += (_, _) => said++;
        await Task.Delay(500, TestContext.Current.CancellationToken);
        Assert.Equal(0, said);
    }

    /// <summary>Found by the review of #394: the game can start while a change is made, and the doors then stayed until a click.</summary>
    [AvaloniaFact]
    public async Task AChangeThatEnds_ClosesTheDoors_AndOneStillRunningIsSaidAfterThem()
    {
        _host.Animations.AreOn = true;
        var (_, viewModel) = await OpenHomeAsync();
        var moment = viewModel.Home.Moment;
        (moment.WindowStays, moment.CardStays) = (TimeSpan.FromMilliseconds(20), TimeSpan.Zero);
        var made = new TaskCompletionSource<bool>();
        var change = viewModel.Change.RunAsync("A change", _ => made.Task);

        await viewModel.Launch.LaunchCommand.ExecuteAsync(null);
        await UntilAsync(() => moment.Card?.Kind == HomeHeadlineKind.MakingChanges);

        moment.WindowStays = TimeSpan.FromMinutes(1);
        _ = moment.StartAsync();
        Assert.NotNull(moment.Filling);
        made.SetResult(true);
        await change;
        Assert.Null(moment.Filling);
        Assert.Null(moment.Card);
    }

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task Play_WithMotionOff_OrInKorcari_IsTheCardAtOnce(bool animations, bool korcari)
    {
        _host.Animations.AreOn = animations;
        var (window, viewModel) = await OpenHomeAsync();
        viewModel.Home.Moment.CardStays = TimeSpan.FromMinutes(1);
        if (korcari)
        {
            Switcher.Apply(AppThemes.Korcari);
        }

        viewModel.SelectedPage = MainWindowViewModel.ModsPage;
        await viewModel.Launch.LaunchCommand.ExecuteAsync(null);
        window.UpdateLayout();

        Assert.Null(viewModel.Home.Moment.Filling);
        Assert.Equal(MainWindowViewModel.HomePage, viewModel.SelectedPage);
        Assert.Equal("Starting your game", viewModel.Home.Card.Title);
        Assert.False(window.GetVisualDescendants().OfType<ItemsControl>().Single(steps => steps.Name == "FirstSteps").IsEffectivelyVisible);
        Assert.Equal("mark-shield-play-doors-flung-open", window.GetVisualDescendants().OfType<TintedMask>().Single(mask => mask.Name == "HeadlineMark").Mark);
        Screenshots.Save(window, korcari ? "p2.11-08-starting-korcari" : "p2.11-08-starting");
    }

    [AvaloniaFact]
    public async Task AGameThatDidntStart_ShowsNoMoment()
    {
        _host.Animations.AreOn = true;
        var (_, viewModel) = await OpenHomeAsync();
        viewModel.SelectedPage = MainWindowViewModel.ModsPage;
        viewModel.Launch.ProfileName = "Gone";

        await viewModel.Launch.LaunchCommand.ExecuteAsync(null);

        Assert.True(viewModel.Launch.IsError);
        Assert.Null(viewModel.Home.Moment.Filling);
        Assert.Null(viewModel.Home.Moment.Card);
        Assert.Equal(MainWindowViewModel.ModsPage, viewModel.SelectedPage);
    }

    private static TintedMask Doors(Window window) =>
        window.GetVisualDescendants().OfType<TintedMask>().Single(mask => mask.Name == "Doors");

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
