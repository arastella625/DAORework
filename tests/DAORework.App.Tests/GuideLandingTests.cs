using Avalonia.Headless.XUnit;
using DAORework.App.Controls;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Mods;
using Xunit;
using static DAORework.App.Tests.FirstRunScenario;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>
/// The first mod's book is seen on the bookcase before the guide goes on (ADR-0072 §4, amended 2026-12-28), and the wait
/// never moves a player who has gone somewhere else meanwhile.
/// </summary>
public sealed class GuideLandingTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly FirstRunScenario _first;
    private readonly ModsTabScenario _mods;
    private readonly List<TimeSpan> _waits = [];
    private readonly TaskCompletionSource _seen = new();

    public GuideLandingTests()
    {
        _first = new FirstRunScenario(_host);
        _mods = new ModsTabScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task TheFirstBook_IsSeen_ThenTheGuideGoesOn()
    {
        var (window, viewModel) = await AddTheFirstModAsync();
        var guide = viewModel.Home.Guide;

        Assert.Equal(GuideStepKind.AddMods, guide.Current!.Kind);
        Assert.Equal([CozyGuideViewModel.Landing], _waits);
        Assert.Single(Shown<ShelvedBooks>(window, "GuideBooks").Ids!);
        Assert.True(guide.Lanterns[1].IsDone && guide.Lanterns[1].JustLit); // Its lantern is lit already…
        Assert.Equal("Next", guide.NextLabel); // …and nobody has to wait.
        Screenshots.Save(window, "guide-first-book");

        guide.Follow(viewModel.ModsTab.NextMove.Facts!); // The window looking again changes nothing.
        Assert.Equal(GuideStepKind.AddMods, guide.Current!.Kind);
        Assert.Single(_waits);

        await SeenAsync(window);
        Assert.Equal(GuideStepKind.TurnThemOn, guide.Current!.Kind);
        Assert.True(guide.Lanterns[1].JustLit);
        Assert.Equal("GuideButton", Focused(window));
    }

    [AvaloniaFact]
    public async Task Next_DoesntWait_AndIsntMovedAgain()
    {
        var (window, viewModel) = await AddTheFirstModAsync();
        var guide = viewModel.Home.Guide;

        guide.NextCommand.Execute(null);
        Assert.Equal(GuideStepKind.TurnThemOn, guide.Current!.Kind);
        guide.GoToCommand.Execute(guide.Lanterns[1]); // Back to look at the book.
        await SeenAsync(window);

        Assert.Equal(GuideStepKind.AddMods, guide.Current!.Kind); // Where the player went.
    }

    [AvaloniaFact]
    public async Task Skipped_WhileItWaits_StaysSkipped()
    {
        var (window, viewModel) = await AddTheFirstModAsync();
        var guide = viewModel.Home.Guide;

        await guide.SkipCommand.ExecuteAsync(null);
        await SeenAsync(window);

        Assert.False(guide.IsShown);
        Assert.Equal(GuideStepKind.AddMods, guide.Current!.Kind);
    }

    [AvaloniaFact]
    public async Task AModTakenOutAgain_WhileItWaits_LeavesTheGuideOnAddMods()
    {
        var (window, viewModel) = await AddTheFirstModAsync();
        var guide = viewModel.Home.Guide;

        guide.Follow(viewModel.ModsTab.NextMove.Facts! with { InLibrary = 0 });
        await SeenAsync(window);

        Assert.Equal((GuideStepKind.AddMods, false), (guide.Current!.Kind, guide.IsDone));
    }

    [AvaloniaFact]
    public async Task ModsFoundInTheGame_HaveNoBook_SoItDoesntWait()
    {
        var (_, viewModel) = await StartTheGuideAsync();
        var guide = viewModel.Home.Guide;

        guide.Follow(viewModel.ModsTab.NextMove.Facts! with { FoundInGame = 2 });

        Assert.Equal(GuideStepKind.TurnThemOn, guide.Current!.Kind);
        Assert.Empty(_waits);
    }

    private async Task SeenAsync(MainWindow window)
    {
        _seen.SetResult();
        await Task.Yield();
        Settle(window);
    }

    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> AddTheFirstModAsync()
    {
        var (window, viewModel) = await StartTheGuideAsync();
        await _mods.ImportHairPackAsync(viewModel);
        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        Settle(window);
        return (window, viewModel);
    }

    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> StartTheGuideAsync()
    {
        var (window, viewModel) = await _first.OpenAsync();
        await FindYourGameAsync(window, viewModel);
        await PressAsync(window, "HallButton", () => viewModel.Home.Guide.IsShown);
        viewModel.Home.Guide.WaitAsync = (wait, _) =>
        {
            _waits.Add(wait);
            return _seen.Task;
        };
        return (window, viewModel);
    }
}
