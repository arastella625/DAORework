using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;

namespace DAORework.App.Controls;

/// <summary>
/// Holds a sheet that asks something in the window's middle, over a veil (ADR-0066 §4): nothing under it can be used until
/// it's answered, and one taller than the window scrolls. Shown, it takes the focus and keeps Tab inside; Escape runs
/// <see cref="CancelCommand"/>; and answered, the focus goes back to where it was. Its place is over the whole window.
/// As <c>side</c> it is down the window's right, the list still there beside it (ADR-0066 §3), and a click there closes it.
/// </summary>
/// <remarks>It starts on its main button, but once something has been pressed it never lands there: the next Enter would agree to what nobody has read.</remarks>
public sealed class AskSheet : ContentControl
{
    public static readonly StyledProperty<ICommand?> CancelCommandProperty = AvaloniaProperty.Register<AskSheet, ICommand?>(nameof(CancelCommand));

    private static int _latest;

    private IInputElement? _opener;
    private IInputElement? _outside; // What had the focus last, not counting what's in here.
    private IInputElement? _inside;
    private InputElement? _working; // What was pressed in here, and can't be again until it's done.
    private IInputElement? _standIn; // What has the focus for it meanwhile.
    private bool _isUp;
    private Key? _down;
    private Key? _ignored; // The key that opened it, until it's let go.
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
        _window?.AddHandler(KeyDownEvent, HearPress, RoutingStrategies.Tunnel, handledEventsToo: true);
        _window?.AddHandler(KeyUpEvent, HearLetGo, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _window?.RemoveHandler(GotFocusEvent, Remember);
        _window?.RemoveHandler(KeyDownEvent, HearPress);
        _window?.RemoveHandler(KeyUpEvent, HearLetGo);
        _window = null;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty && _window is not null)
        {
            _ignored = IsVisible ? _down : null;
            if (IsVisible)
            {
                Classes.Set("arriving", Motion.GetIsOn(this)); // Once, as it opens.
                ZIndex = ++_latest; // Over any that is up already, as this has the focus.
            }

            // Once what's in it has been laid out, and a menu that opened it has gone and has the focus back. A preview
            // planned again goes and comes back at once, so only what's true by then counts.
            Dispatcher.UIThread.Post(Settle, DispatcherPriority.Loaded);
        }
        else if (change.Property == IsEffectivelyEnabledProperty && IsEffectivelyEnabled && IsVisible)
        {
            Dispatcher.UIThread.Post(FocusIfLost, DispatcherPriority.Loaded); // It's off while a change is made.
        }
    }

    // Not the second press of a double click, whose first opened it.
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerPressed(e);
        if (Classes.Contains("side") && e is { ClickCount: 1, Source: Visual pressed } && Content is Visual sheet && !pressed.GetSelfAndVisualAncestors().Contains(sheet))
        {
            e.Handled = Cancel();
        }
    }

    // What was pressed can't be pressed again while it works, and what's disabled, or gone as a switch that has moved, loses
    // the focus to nothing: the next Tab would go under the sheet, and Escape nowhere. What works has it back once it's done,
    // so a preview it opened gives it back there.
    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnLostFocus(e);
        if (IsVisible && e.Source is InputElement lost && !(lost.IsEffectivelyEnabled && lost.IsEffectivelyVisible))
        {
            StopWaiting();
            if (lost is Button { Command: IAsyncRelayCommand { IsRunning: true } })
            {
                _working = lost;
                _working.PropertyChanged += GiveBack;
            }

            Dispatcher.UIThread.Post(FocusIfLost, DispatcherPriority.Loaded);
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

    private bool HasNothing() => _window?.FocusManager?.GetFocusedElement() is null;

    // A key held down comes again and again: the one that opened this would go on to press its main button.
    private void HearPress(object? sender, KeyEventArgs e)
    {
        _down = e.Key;
        e.Handled |= IsVisible && e.Key == _ignored;
    }

    private void HearLetGo(object? sender, KeyEventArgs e) => (_down, _ignored) = (null, null);

    // Unless the player has gone elsewhere meanwhile.
    private void GiveBack(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsEffectivelyEnabledProperty && _working is { IsEffectivelyEnabled: true } done)
        {
            StopWaiting();
            if (HasNothing() || _window?.FocusManager?.GetFocusedElement() == _standIn)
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
        if (IsVisible)
        {
            _opener ??= _outside;
            if (!FocusInside())
            {
                FocusFirst(orMainButton: !_isUp);
            }

            _isUp = true;
            return;
        }

        StopWaiting();
        if (_opener is { } opener && !opener.Focus())
        {
            (opener as Visual)?.FindAncestorOfType<AskSheet>()?.FocusFirst(orMainButton: false); // Gone, as a switch that has moved: the sheet it was on is still up.
        }

        (_opener, _inside, _isUp) = (null, null, false);
    }

    // It may have it back by then, if what was pressed was done at once.
    private void FocusIfLost()
    {
        if (HasNothing())
        {
            if (!FocusInside())
            {
                FocusFirst(orMainButton: false);
            }

            _standIn = _window?.FocusManager?.GetFocusedElement();
        }
    }

    private bool FocusInside() => _inside is Control { IsEffectivelyVisible: true, IsEffectivelyEnabled: true } && _inside.Focus();

    // What has to be filled in, or else the main button, as the mock has it.
    private void FocusFirst(bool orMainButton)
    {
        var all = this.GetVisualDescendants().OfType<Control>().Where(control => control is { Focusable: true, IsTabStop: true, IsEffectivelyVisible: true, IsEffectivelyEnabled: true }).ToList();
        (all.Find(control => control is TextBox or ComboBox { SelectedItem: null } or CheckBox { IsChecked: false })
            ?? all.Find(control => control.Classes.Contains("accent") == orMainButton)
            ?? all.FirstOrDefault())?.Focus();
    }
}
