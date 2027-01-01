using Avalonia.Controls;
using Avalonia.Interactivity;
using DAORework.App.Controls;
using DAORework.App.Themes;
using DAORework.App.ViewModels;

namespace DAORework.App.Views;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        OpeningSize.FitToScreen(this);
        Opened += (_, _) => _ = (DataContext as MainWindowViewModel)?.InitializeAsync();

        // A player coming back from their browser is the moment that matters (ADR-0034 §3).
        Activated += (_, _) => _ = (DataContext as MainWindowViewModel)?.ModsTab.NewDownloads.LookAsync();
        Activated += (_, _) => (DataContext as MainWindowViewModel)?.Home.Motion.Refresh(); // Windows' setting may have changed meanwhile.
        Activated += (_, _) => RefreshHandover(); // Mid-handover, the player may have purged or deployed in Vortex meanwhile.
        Activated += (_, _) => (DataContext as MainWindowViewModel)?.Fixes.LookAgain();
        Activated += (_, _) => LookAtTheHallAgain(); // The game may have made its saves folder, or DirectX been installed, meanwhile.
        FocusScrolling.ByKeyboardOnly(this);
        ShowPlaysMoment();
    }

    private void RefreshHandover()
    {
        if ((DataContext as MainWindowViewModel)?.ModsTab.Handover is { IsShown: true } handover)
        {
            _ = handover.RefreshAsync();
        }
    }

    private void LookAtTheHallAgain()
    {
        if (DataContext is MainWindowViewModel { Home.First.WaitsForAFix: true } window)
        {
            window.CheckAgain();
        }
    }

    // Over the whole window, only where pictures move and the look draws them (ADR-0066 §2). A click or any key skips it,
    // and so does the game's own window as it comes in front. The Hall's lanterns light in turn there too (ADR-0072 §5).
    private void ShowPlaysMoment()
    {
        Opened += (_, _) =>
        {
            if (DataContext is MainWindowViewModel window)
            {
                window.Home.Moment.MayFillTheWindow = Moves;
                window.Home.First.LightsInTurn = Moves;
            }
        };
        Deactivated += (_, _) => Skip(null);
        AddHandler(KeyDownEvent, (_, e) => Skip(e), RoutingStrategies.Tunnel);
        AddHandler(PointerPressedEvent, (_, e) => Skip(e), RoutingStrategies.Tunnel);

        void Skip(RoutedEventArgs? pressed)
        {
            if ((DataContext as MainWindowViewModel)?.Home.Moment is { Filling: not null } moment)
            {
                moment.SkipCommand.Execute(null);
                pressed?.Handled = true; // It skips, and does nothing to what is under it.
            }
        }

        bool Moves() =>
            Motion.GetIsOn(this) && this.TryFindResource(GildedResources.OrnamentOpacity, ActualThemeVariant, out var ornament) && ornament is > 0d;
    }
}
