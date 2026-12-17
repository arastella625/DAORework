using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace DAORework.App.Controls;

/// <summary>
/// A list that builds only the rows on screen, and that Tab still goes through from the first row to the last: the row
/// Tab needs next is built when it is needed, where Tab would otherwise leave the list at the last row there is.
/// </summary>
public sealed class RowsAsNeeded : ItemsControl, ICustomKeyboardNavigation
{
    // Rows are used again as the list scrolls, so their order in the tree isn't theirs on screen. As one stop, past its
    // last row Tab leaves the list rather than going to whichever row the tree has next.
    public RowsAsNeeded() => KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Once);

    protected override Type StyleKeyOverride => typeof(ItemsControl);

    /// <summary>What Tab goes to from <paramref name="element"/>, which is in the list or just outside it.</summary>
    public (bool handled, IInputElement? next) GetNext(IInputElement element, NavigationDirection direction)
    {
        if (direction is not (NavigationDirection.Next or NavigationDirection.Previous) || element is not Visual from)
        {
            return (false, null);
        }

        var by = direction == NavigationDirection.Next ? 1 : -1;
        if (RowOf(from) is not { } row)
        {
            var first = StopIn(by > 0 ? 0 : ItemCount - 1, by); // Coming into the list, at whichever end.
            return (first is not null, first);
        }

        ScrollIntoView(IndexFromContainer(row)); // It may have been scrolled away since.
        var stops = Stops(row);
        var at = stops.IndexOf(element) + by;
        var next = at >= 0 && at < stops.Count ? stops[at] : StopIn(IndexFromContainer(row) + by, by);
        return (next is not null, next); // Past either end, Tab goes on as it would from any control.
    }

    /// <summary>The panel keeps the row named here when it's scrolled out of view. Any other it clears, and the focus with it.</summary>
    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnGotFocus(e);
        if (e.Source is Visual focused && RowOf(focused) is { } row)
        {
            KeyboardNavigation.SetTabOnceActiveElement(this, row);
        }
    }

    private Control? RowOf(Visual within) => within.GetSelfAndVisualAncestors().OfType<Control>().FirstOrDefault(c => IndexFromContainer(c) >= 0);

    // The nearest row from there on with something to stop at, brought into view, which builds it.
    private IInputElement? StopIn(int index, int by)
    {
        for (; index >= 0 && index < ItemCount; index += by)
        {
            ScrollIntoView(index);
            if (ContainerFromIndex(index) is { } row && Stops(row) is { Count: > 0 } stops)
            {
                return by > 0 ? stops[0] : stops[^1];
            }
        }

        return null;
    }

    private static List<IInputElement> Stops(Control row) =>
        [.. row.GetVisualDescendants().OfType<InputElement>().Where(e => e.Focusable && e.IsEffectivelyEnabled && e.IsEffectivelyVisible && KeyboardNavigation.GetIsTabStop(e))];
}
