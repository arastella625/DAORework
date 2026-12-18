using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;

namespace DAORework.App.Views;

/// <summary>
/// The Mods tab's <i>Arrange</i>: the mods whose order matters and the files they share (P2.5-05, ADR-0066 §3). A mod is
/// moved by its grip (ADR-0038) with plain pointer events, since it never leaves this list: dropping it plans one move,
/// like the buttons. Every move builds the rows again, so the keyboard is put back on the button that was pressed, the way
/// it got there.
/// </summary>
public sealed partial class LoadOrderPanel : UserControl
{
    private ArrangeRow? _dragged;
    private ArrangeList? _list;
    private (string Mod, string? Button, NavigationMethod How)? _on;

    public LoadOrderPanel()
    {
        InitializeComponent();
        Order.AddHandler(PointerPressedEvent, OnPressed, RoutingStrategies.Bubble);
        Order.AddHandler(PointerMovedEvent, OnMoved, RoutingStrategies.Bubble);
        Order.AddHandler(PointerReleasedEvent, OnReleased, RoutingStrategies.Bubble);
        Order.AddHandler(PointerCaptureLostEvent, (_, _) => EndDrag(), RoutingStrategies.Bubble);
        AddHandler(
            GotFocusEvent,
            (_, e) => _on = (e.Source as StyledElement)?.DataContext is ArrangeRow row ? (row.Row.Id, (e.Source as Control)?.Name, e.NavigationMethod) : null,
            handledEventsToo: true);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_list is not null)
        {
            _list.Shown.CollectionChanged -= KeepTheKeyboard;
        }

        _list = DataContext as ArrangeList;
        if (_list is not null)
        {
            _list.Shown.CollectionChanged += KeepTheKeyboard;
        }
    }

    private void KeepTheKeyboard(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_on is { } on)
        {
            Dispatcher.UIThread.Post(() => GoBackTo(on), DispatcherPriority.Background);
        }
    }

    private void GoBackTo((string Mod, string? Button, NavigationMethod How) on)
    {
        if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is not null)
        {
            return;
        }

        var row = Rows().FirstOrDefault(r => r.DataContext is ArrangeRow shown && string.Equals(shown.Row.Id, on.Mod, StringComparison.OrdinalIgnoreCase));
        row?.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == on.Button)?.Focus(on.How); // As it came, so a click shows no keyboard ring.
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is StyledElement { DataContext: ArrangeRow row } grip && grip.Classes.Contains("dragGrip")
            && e.GetCurrentPoint(Order).Properties.IsLeftButtonPressed)
        {
            _dragged = row;
            e.Pointer.Capture(Order);
            e.Handled = true;
        }
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (_dragged is null)
        {
            return;
        }

        var rows = Rows();
        var gap = ArrangeDrop.Gap(Middles(rows), e.GetPosition(Order).Y);
        DropLine.Margin = new Thickness(0, gap == 0 ? 0 : rows[gap - 1].Bounds.Bottom, 0, 0);
        DropLine.IsVisible = true;
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_dragged is { } row && _list is { } list)
        {
            var gap = ArrangeDrop.Gap(Middles(Rows()), e.GetPosition(Order).Y);
            e.Pointer.Capture(null);
            _ = list.LoadOrder.MoveToPlaceAsync(row.Row, list.PlaceFor(row, gap));
        }

        EndDrag();
    }

    private void EndDrag()
    {
        _dragged = null;
        DropLine.IsVisible = false;
    }

    private List<Control> Rows() =>
        [.. Enumerable.Range(0, Order.ItemCount).Select(Order.ContainerFromIndex).OfType<Control>()];

    private static List<double> Middles(List<Control> rows) => [.. rows.Select(r => r.Bounds.Top + (r.Bounds.Height / 2))];
}
