using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using DAORework.App.ViewModels;

namespace DAORework.App.Views;

public sealed partial class ModsListPanel : UserControl
{
    private ModsTabViewModel? _tab;

    public ModsListPanel()
    {
        InitializeComponent();
    }

    /// <summary>The page keeps its place between tabs, so what Home opens, such as <i>Find the problem mod</i>, could be out of sight (P2.6-63).</summary>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_tab is not null)
        {
            _tab.Filter.OpenedFromHome -= BringCardsIntoView;
            _tab.Library.About.Closed -= GoToTheModShownLast;
        }

        _tab = DataContext as ModsTabViewModel;
        if (_tab is not null)
        {
            _tab.Filter.OpenedFromHome += BringCardsIntoView;
            _tab.Library.About.Closed += GoToTheModShownLast;
        }
    }

    private void BringCardsIntoView(object? sender, EventArgs e) =>
        Dispatcher.UIThread.Post(() => KindCards.BringIntoView(), DispatcherPriority.Background);

    // Previous and Next may have gone far from the row that opened the sheet, and its rows may have come or gone since.
    private void GoToTheModShownLast(object? sender, EventArgs e) =>
        Dispatcher.UIThread.Post(
            () =>
            {
                if (_tab?.Library.About is { IsOpen: false, LastShown: { } shown } && _tab.Filter.VisibleMods.FirstOrDefault(m => m.Id == shown.Id) is { } row)
                {
                    FocusTheMod(row);
                }
            },
            DispatcherPriority.Background);

    // Its row in List, or its card in Cards, whose row of cards is brought into view first.
    private void FocusTheMod(LibraryModRow mod)
    {
        var cards = _tab!.Layout.AsCards;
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
