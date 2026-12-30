using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using DAORework.App.ViewModels;

namespace DAORework.App.Views;

public sealed partial class ModsListPanel : UserControl
{
    private ModsTabViewModel? _tab;
    private (string Id, int At)? _last; // The mod the keyboard was on last, here or on its sheet, and its place in the list.

    public ModsListPanel()
    {
        InitializeComponent();
        AddHandler(GotFocusEvent, (_, e) => Remember((e.Source as StyledElement)?.DataContext as LibraryModRow), handledEventsToo: true);
    }

    /// <summary>The page keeps its place between tabs, so what Home opens, such as <i>Find the problem mod</i>, could be out of sight (P2.6-63).</summary>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_tab is not null)
        {
            _tab.Filter.OpenedFromHome -= BringCardsIntoView;
            _tab.Library.About.Opened -= RememberShown;
            _tab.Library.About.Closed -= GoBack;
        }

        _tab = DataContext as ModsTabViewModel;
        if (_tab is not null)
        {
            _tab.Filter.OpenedFromHome += BringCardsIntoView;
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

    private void BringCardsIntoView(object? sender, EventArgs e) =>
        Dispatcher.UIThread.Post(() => KindCards.BringIntoView(), DispatcherPriority.Background);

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
        if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is null)
        {
            GoTo(_last);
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
        if (item is null || this.GetLogicalDescendants().OfType<ItemsControl>().FirstOrDefault(i => i.Name == (cards ? "LibraryCards" : "LibraryMods")) is not { } list)
        {
            return;
        }

        list.ScrollIntoView(item);
        list.ContainerFromItem(item)?.GetLogicalDescendants().OfType<Button>()
            .FirstOrDefault(b => b.Name == (cards ? "CardName" : "ModDetails") && b.DataContext == mod)?.Focus();
    }
}
