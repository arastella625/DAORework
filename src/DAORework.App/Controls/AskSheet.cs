using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace DAORework.App.Controls;

/// <summary>
/// Holds a sheet that asks something in the window's middle, over a veil (ADR-0066 §4): nothing under it can be used until
/// it's answered, and one taller than the window scrolls. Shown, it takes the focus and keeps Tab inside; Escape runs
/// <see cref="CancelCommand"/>; and answered, the focus goes back to where it was. Its place is over the whole window.
/// </summary>
public sealed class AskSheet : ContentControl
{
    public static readonly StyledProperty<ICommand?> CancelCommandProperty = AvaloniaProperty.Register<AskSheet, ICommand?>(nameof(CancelCommand));

    private IInputElement? _opener;

    static AskSheet()
    {
        KeyboardNavigation.TabNavigationProperty.OverrideDefaultValue<AskSheet>(KeyboardNavigationMode.Cycle);
    }

    public ICommand? CancelCommand
    {
        get => GetValue(CancelCommandProperty);
        set => SetValue(CancelCommandProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property != IsVisibleProperty || TopLevel.GetTopLevel(this) is not { } window)
        {
            return;
        }

        if (IsVisible)
        {
            // Once what's in it has been laid out, and a menu that opened it has gone and has the focus back.
            Dispatcher.UIThread.Post(
                () =>
                {
                    if (IsVisible)
                    {
                        _opener ??= window.FocusManager?.GetFocusedElement();
                        FocusFirst();
                    }
                },
                DispatcherPriority.Loaded);
        }
        else
        {
            _opener?.Focus();
            _opener = null;
        }
    }

    // Create, pressed, can't be pressed again while it works, and what's disabled loses the focus to nothing: the next Tab
    // would go under the sheet, and Escape nowhere.
    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnLostFocus(e);
        if (IsVisible && e.Source is InputElement { IsEffectivelyEnabled: false })
        {
            Dispatcher.UIThread.Post(FocusFirst, DispatcherPriority.Loaded);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        if (!e.Handled && e.Key == Key.Escape && CancelCommand is { } cancel && cancel.CanExecute(null))
        {
            cancel.Execute(null);
            e.Handled = true;
        }
    }

    private void FocusFirst() =>
        this.GetVisualDescendants().OfType<Control>().FirstOrDefault(control => control is { Focusable: true, IsTabStop: true, IsEffectivelyVisible: true, IsEffectivelyEnabled: true })?.Focus();
}
