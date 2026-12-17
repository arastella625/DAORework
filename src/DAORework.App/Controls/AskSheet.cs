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
/// As <c>side</c> it is down the window's right, the list still there beside it (ADR-0066 §3), and a click there closes it.
/// </summary>
public sealed class AskSheet : ContentControl
{
    public static readonly StyledProperty<ICommand?> CancelCommandProperty = AvaloniaProperty.Register<AskSheet, ICommand?>(nameof(CancelCommand));

    private IInputElement? _opener;
    private IInputElement? _outside; // What had the focus last, not counting what's in here.
    private IInputElement? _inside;
    private InputElement? _working; // What was pressed in here, and can't be again until it's done.
    private TopLevel? _window;

    static AskSheet()
    {
        KeyboardNavigation.TabNavigationProperty.OverrideDefaultValue<AskSheet>(KeyboardNavigationMode.Cycle);
    }

    public ICommand? CancelCommand
    {
        get => GetValue(CancelCommandProperty);
        set => SetValue(CancelCommandProperty, value);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _window = TopLevel.GetTopLevel(this);
        _window?.AddHandler(GotFocusEvent, Remember, handledEventsToo: true);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _window?.RemoveHandler(GotFocusEvent, Remember);
        _window = null;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty && _window is not null)
        {
            if (IsVisible)
            {
                Classes.Set("arriving", Motion.GetIsOn(this)); // Once, as it opens.
            }

            // Once what's in it has been laid out, and a menu that opened it has gone and has the focus back. A preview
            // planned again goes and comes back at once, so only what's true by then counts.
            Dispatcher.UIThread.Post(Settle, DispatcherPriority.Loaded);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerPressed(e);
        if (Classes.Contains("side") && e.Source is Visual pressed && Content is Visual sheet && sheet != pressed && !sheet.IsVisualAncestorOf(pressed))
        {
            e.Handled = Cancel();
        }
    }

    // Create, pressed, can't be pressed again while it works, and what's disabled, or gone as a switch that has moved, loses
    // the focus to nothing: the next Tab would go under the sheet, and Escape nowhere. It has it back once it's done, so a
    // preview it opened gives it back there.
    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnLostFocus(e);
        if (IsVisible && e.Source is InputElement pressed && !(pressed.IsEffectivelyEnabled && pressed.IsEffectivelyVisible))
        {
            StopWaiting();
            _working = pressed;
            pressed.PropertyChanged += GiveBack;
            Dispatcher.UIThread.Post(FocusFirstIfLost, DispatcherPriority.Loaded);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        if (!e.Handled && e.Key == Key.Escape)
        {
            e.Handled = Cancel();
        }
    }

    private void GiveBack(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsEffectivelyEnabledProperty && _working is { IsEffectivelyEnabled: true } done)
        {
            StopWaiting();
            if (_window?.FocusManager?.GetFocusedElement() is not Visual focused || this.IsVisualAncestorOf(focused))
            {
                done.Focus();
            }
        }
    }

    private void StopWaiting()
    {
        _working?.PropertyChanged -= GiveBack;
        _working = null;
    }

    private bool Cancel()
    {
        if (CancelCommand is not { } cancel || !cancel.CanExecute(null))
        {
            return false;
        }

        cancel.Execute(null);
        return true;
    }

    // What opens a sheet is often a button that can't be pressed while the sheet is worked out, and so has lost the focus by now.
    private void Remember(object? sender, FocusChangedEventArgs e)
    {
        if (e.Source is Visual focused and IInputElement element)
        {
            if (this.IsVisualAncestorOf(focused))
            {
                _inside = element;
            }
            else
            {
                _outside = element;
            }
        }
    }

    private void Settle()
    {
        if (!IsVisible)
        {
            StopWaiting();
            if (_opener is { } opener && !opener.Focus())
            {
                (opener as Visual)?.FindAncestorOfType<AskSheet>()?.FocusFirst(); // Gone, as a switch that has moved: the sheet it was on is still up.
            }

            (_opener, _inside) = (null, null);
            return;
        }

        _opener ??= _outside;
        if (_inside is not Control { IsEffectivelyVisible: true, IsEffectivelyEnabled: true } || !_inside.Focus())
        {
            FocusFirst();
        }
    }

    // It may have it back by then, if what was pressed was done at once.
    private void FocusFirstIfLost()
    {
        if (_window?.FocusManager?.GetFocusedElement() is null)
        {
            FocusFirst();
        }
    }

    // What has to be filled in, or else the main button, as the mock has it.
    private void FocusFirst()
    {
        var all = this.GetVisualDescendants().OfType<Control>().Where(control => control is { Focusable: true, IsTabStop: true, IsEffectivelyVisible: true, IsEffectivelyEnabled: true }).ToList();
        (all.Find(control => control is TextBox or ComboBox { SelectedItem: null } or CheckBox { IsChecked: false })
            ?? all.Find(control => control.Classes.Contains("accent"))
            ?? all.FirstOrDefault())?.Focus();
    }
}
