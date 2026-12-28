using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Common;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>
/// A player's first run (ADR-0072): the window opened with no profile, <i>Find your game</i> pressed from the keyboard,
/// and the Hall's lanterns counted as they light. Its waits are written down, not waited.
/// </summary>
internal sealed class FirstRunScenario(AppTestHost host)
{
    public List<TimeSpan> Waits { get; } = [];

    /// <summary>Gets each count of lit lanterns in turn.</summary>
    public List<int> Lit { get; } = [];

    /// <summary>Opens the window as a player's first run does, with the game where Steam put it or nowhere.</summary>
    public async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenAsync(bool withGame = true)
    {
        if (withGame)
        {
            SeedGame();
        }

        var viewModel = host.Resolve<MainWindowViewModel>();
        viewModel.Home.Moment.CardStays = TimeSpan.Zero; // The moments have their own tests.
        var first = viewModel.Home.First;
        first.WaitAsync = (wait, _) =>
        {
            Waits.Add(wait);
            return Task.CompletedTask;
        };
        viewModel.Home.Guide.WaitAsync = (_, _) => Task.CompletedTask; // GuideLandingTests waits.
        first.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(FirstRunViewModel.Lit))
            {
                Lit.Add(first.Lit);
            }
        };
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        Settle(window);
        return (window, viewModel);
    }

    /// <summary>The game where Steam put it, with nothing in its override folder for DAORework to take over.</summary>
    public void SeedGame()
    {
        host.SeedRealisticInstall();
        var overrides = GamePaths.OverrideDirectory(GamePaths.DefaultDocumentsDirectory(host.KnownFolders.MyDocuments));
        host.FileSystem.Directory.Delete(overrides, recursive: true);
    }

    /// <summary>Presses <i>Find your game</i> with the keyboard, which makes the profile, and waits for the Hall to settle.</summary>
    public static async Task FindYourGameAsync(MainWindow window, MainWindowViewModel viewModel)
    {
        await HomeScenario.PressAsync(window, "FindYourGameButton", () => viewModel.Profiles.SelectedProfile is not null);
        var first = viewModel.Home.First;
        await HomeScenario.UntilAsync(() => first.NoGame || first.HallButton is not null); // The new profile's own check.
        Settle(window);
    }

    /// <summary>The name of what has the keyboard, once the window has settled.</summary>
    public static string? Focused(Window window)
    {
        Settle(window);
        return (window.FocusManager?.GetFocusedElement() as Control)?.Name;
    }

    public static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    /// <summary>The accent buttons on the card that shows: one (VOICE).</summary>
    public static IReadOnlyList<Button> Accents(Window window) =>
        [.. Buttons(window).Where(button => button.Classes.Contains("accent"))];

    /// <summary>The shown card's buttons smaller than 24 by 24 (ADR-0066 §9): none.</summary>
    public static IReadOnlyList<string> Small(Window window) =>
        [.. Buttons(window).Where(button => button.Bounds.Width < 24 || button.Bounds.Height < 24).Select(button => button.Name ?? "?")];

    /// <summary>The first run's card, or the guide's, whichever shows.</summary>
    public static Controls.Card ShownCard(Window window) =>
        window.GetVisualDescendants().OfType<Controls.Card>()
            .Single(card => card.IsEffectivelyVisible && card.FindAncestorOfType<UserControl>() is FirstRunCard or GuideCard);

    private static IEnumerable<Button> Buttons(Window window) =>
        ShownCard(window).GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible);
}
