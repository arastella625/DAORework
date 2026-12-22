using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.ViewModels;

namespace DAORework.App.Views;

public sealed partial class HomePage : UserControl
{
    // What a first-run card or a guide step changes as it goes: the card shown, and the buttons on it.
    private static readonly HashSet<string> _moves =
    [
        nameof(HomeViewModel.ShowsFirst), nameof(HomeViewModel.ShowsGuide), nameof(FirstRunViewModel.Stage),
        nameof(FirstRunViewModel.HallButton), nameof(CozyGuideViewModel.Current), nameof(GuideDownloadsViewModel.Cards),
    ];

    private HomeViewModel? _home;
    private TopLevel? _top;
    private NavigationMethod? _here; // How the focus last came to Home; null once it went elsewhere.

    public HomePage()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Follow(DataContext as HomeViewModel);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _top = TopLevel.GetTopLevel(this);
        _top?.AddHandler(GotFocusEvent, Remember, handledEventsToo: true);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _top?.RemoveHandler(GotFocusEvent, Remember);
        _top = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void Follow(HomeViewModel? home)
    {
        if (_home is { } old)
        {
            old.PropertyChanged -= OnMoved;
            old.First.PropertyChanged -= OnMoved;
            old.Guide.PropertyChanged -= OnMoved;
            old.Guide.Downloads.PropertyChanged -= OnMoved;
        }

        _home = home;
        if (home is not null)
        {
            home.PropertyChanged += OnMoved;
            home.First.PropertyChanged += OnMoved;
            home.Guide.PropertyChanged += OnMoved;
            home.Guide.Downloads.PropertyChanged += OnMoved;
        }
    }

    // A sheet opened from Home, as Find your game's, leaves the focus Home's until it closes.
    private void Remember(object? sender, FocusChangedEventArgs e)
    {
        if (e.Source is not Visual focused)
        {
            return;
        }

        if (this.IsVisualAncestorOf(focused))
        {
            _here = e.NavigationMethod;
        }
        else if (focused.FindAncestorOfType<AskSheet>(includeSelf: true) is null)
        {
            _here = null;
        }
    }

    private void OnMoved(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is { } name && _moves.Contains(name))
        {
            Dispatcher.UIThread.Post(KeepTheKeyboard, DispatcherPriority.Background); // Once a sheet that was up has gone.
        }
    }

    // A card that goes takes its focused button with it, which leaves the keyboard nowhere (ADR-0066 §9): the new card's
    // main button takes it, as it came, so a click shows no keyboard ring.
    private void KeepTheKeyboard()
    {
        if (_here is not { } how || _top?.FocusManager?.GetFocusedElement() is Visual { IsEffectivelyVisible: true })
        {
            return;
        }

        // A card never shown holds its buttons in the logical tree alone, where they count as visible: only those on screen.
        // On Add mods with downloads the cards stand in for the step's button, and the first left takes it.
        IEnumerable<Button> main =
        [
            FirstRun.FindYourGameButton, FirstRun.HallButton, FirstRun.ChooseFolderButton, Guide.GuideButton,
            .. Guide.GuideDownloads.GetVisualDescendants().OfType<Button>(), Guide.GuideNextButton,
        ];
        main.FirstOrDefault(button => button.IsEffectivelyVisible && this.IsVisualAncestorOf(button))?.Focus(how);
    }
}
