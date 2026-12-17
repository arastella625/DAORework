using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;

namespace DAORework.App.Views;

public sealed partial class ModsListPanel : UserControl
{
    private ModsTabViewModel? _tab;
    private object? _on; // What the keyboard was on last, here: a mod, a tile, or the page for its own buttons.
    private (string Id, int At)? _last; // The mod the keyboard was on last, here or on its sheet, and its place in the list.

    public ModsListPanel()
    {
        InitializeComponent();
        AddHandler(
            GotFocusEvent,
            (_, e) =>
            {
                _on = (e.Source as StyledElement)?.DataContext;
                Remember(_on as LibraryModRow);
            },
            handledEventsToo: true);
    }

    /// <summary>The page keeps its place between tabs, so what Home opens, such as <i>Find the problem mod</i>, could be out of sight (P2.6-63).</summary>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_tab is not null)
        {
            _tab.Filter.OpenedFromHome -= BringTilesIntoView;
            _tab.Filter.PropertyChanged -= KeepTheKeyboard;
            _tab.Filter.VisibleMods.CollectionChanged -= KeepWhatIsBuiltAgain;
            _tab.Setup.Parts.CollectionChanged -= KeepWhatIsBuiltAgain;
            _tab.Library.About.Opened -= RememberShown;
            _tab.Library.About.Closed -= GoBack;
        }

        _tab = DataContext as ModsTabViewModel;
        if (_tab is not null)
        {
            _tab.Filter.OpenedFromHome += BringTilesIntoView;
            _tab.Filter.PropertyChanged += KeepTheKeyboard;
            _tab.Filter.VisibleMods.CollectionChanged += KeepWhatIsBuiltAgain;
            _tab.Setup.Parts.CollectionChanged += KeepWhatIsBuiltAgain;
            _tab.Library.About.Opened += RememberShown;
            _tab.Library.About.Closed += GoBack;
        }
    }

    // The pages are off while a change is made, and what's disabled loses the focus to nothing.
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == IsEffectivelyEnabledProperty && IsEffectivelyEnabled)
        {
            Dispatcher.UIThread.Post(GoBackIfLost, DispatcherPriority.Background);
        }
    }

    private void BringTilesIntoView(object? sender, EventArgs e) =>
        Dispatcher.UIThread.Post(() => this.BringIntoView(new Rect(0, 0, 1, 1)), DispatcherPriority.Background);

    // Two across where four would leave too little room for their words.
    private void FitTheTiles(object? sender, SizeChangedEventArgs e)
    {
        if (KindTiles.ItemsPanelRoot is UniformGrid tiles)
        {
            tiles.Columns = e.NewSize.Width < 760 ? 2 : 4;
        }
    }

    // Arrange, Show every kind and Find the problem mod go away when pressed, and what goes away takes the focus with it.
    private void KeepTheKeyboard(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ModListFilter.Arranging) or nameof(ModListFilter.Kind) && IsKeyboardFocusWithin)
        {
            var arranged = e.PropertyName == nameof(ModListFilter.Arranging);
            Dispatcher.UIThread.Post(
                () =>
                {
                    if (HasNoFocus())
                    {
                        NextInLine(arranged)?.Focus(NavigationMethod.Tab);
                    }
                },
                DispatcherPriority.Background);
        }
    }

    private InputElement? NextInLine(bool arranged) => _tab?.Filter switch
    {
        { Arranging: true } => DoneArrangingButton,
        { ShowsCombined: true } when arranged => ArrangeOverlapsButton,
        { ShowsCombined: true } => ProblemSearch.GetVisualDescendants().OfType<InputElement>().FirstOrDefault(e => e is { Focusable: true, IsEffectivelyVisible: true, IsEffectivelyEnabled: true }),
        _ => Named("ArrangeButton"),
    };

    // A list or a tile that says something new is built again, and the focus goes with the old one.
    private void KeepWhatIsBuiltAgain(object? sender, EventArgs e)
    {
        if (_on is LibraryModRow)
        {
            Dispatcher.UIThread.Post(GoBackIfLost, DispatcherPriority.Background);
        }
        else if (_on is SetupPart tile)
        {
            Dispatcher.UIThread.Post(() => GoBackTo(tile.Kind), DispatcherPriority.Background);
        }
    }

    private void GoBackTo(ModKindFilter tile)
    {
        if (HasNoFocus())
        {
            KindTiles.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.DataContext is SetupPart part && part.Kind == tile)?.Focus(NavigationMethod.Tab);
        }
    }

    private bool HasNoFocus() => TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is null;

    private Control? Named(string name) => this.GetLogicalDescendants().OfType<Control>().FirstOrDefault(c => c.Name == name);

    private void RememberShown(object? sender, EventArgs e) => Remember(_tab?.Library.About.Mod);

    private void Remember(LibraryModRow? mod)
    {
        if (mod is not null && _tab?.Filter.VisibleMods.IndexOf(mod) is >= 0 and var at)
        {
            _last = (mod.Id, at);
        }
    }

    // Previous and Next may have gone far from the row that opened the sheet, which gets the focus back first.
    private void GoBack(object? sender, EventArgs e)
    {
        var shownLast = _last;
        Dispatcher.UIThread.Post(() => GoTo(shownLast), DispatcherPriority.Background);
    }

    private void GoBackIfLost()
    {
        if (HasNoFocus())
        {
            GoTo(_last ?? (string.Empty, 0)); // With no mod to go back to, the first, as after Select all.
        }
    }

    // Or the one in its place now, when it has gone from the list.
    private void GoTo((string Id, int At)? mod)
    {
        if (_tab?.Library.About is { IsOpen: false } && IsEffectivelyVisible && mod is { } last && _tab.Filter.VisibleMods is { Count: > 0 } shown)
        {
            FocusTheMod(shown.FirstOrDefault(m => m.Id == last.Id) ?? shown[Math.Min(last.At, shown.Count - 1)]);
        }
    }

    // Its row in List, or its card in Cards, whose row of cards is brought into view first.
    private void FocusTheMod(LibraryModRow mod)
    {
        var cards = _tab!.Layout.AsCards; // Asked for only with a tab, above.
        object? item = cards ? _tab.Cards.RowOf(mod) : mod;
        if (item is null || Named(cards ? "LibraryCards" : "LibraryMods") is not ItemsControl list)
        {
            return;
        }

        list.ScrollIntoView(item);
        list.ContainerFromItem(item)?.GetLogicalDescendants().OfType<Button>()
            .FirstOrDefault(b => b.Name == (cards ? "CardName" : "ModDetails") && b.DataContext == mod)?.Focus();
    }
}
