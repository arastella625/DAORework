using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using DAORework.App.Controls;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>What every sheet does with the keyboard and the mouse (ADR-0066 §4), apart from what any one of them asks.</summary>
public sealed class AskSheetScreenTests
{
    private readonly Button _opener = new() { Content = "Open" };
    private readonly Button _main = new() { Content = "Apply", Classes = { "accent" } };
    private readonly Button _cancel = new() { Content = "Cancel" };
    private readonly StackPanel _rows = new();
    private readonly AskSheet _sheet;
    private readonly Window _window;
    private int _applied;
    private int _cancelled;

    public AskSheetScreenTests()
    {
        _main.Click += (_, _) => _applied++;
        var card = new Card { Classes = { "sheet" }, Width = 200, Content = new StackPanel { Children = { _rows, _main, _cancel } } };
        _sheet = new AskSheet { IsVisible = false, Content = card, CancelCommand = new RelayCommand(() => _cancelled++) };
        _window = new Window { Width = 600, Height = 400, Content = new Panel { Children = { new StackPanel { Children = { _opener } }, _sheet } } };
        _window.Show();
        _opener.Focus();
    }

    private IInputElement? Focused => _window.FocusManager?.GetFocusedElement();

    [AvaloniaFact]
    public void ItStartsOnItsMainButton_ButNeverLandsThereOnceSomethingWasPressed()
    {
        var swap = new Button { Content = "Swap" };
        _rows.Children.Add(swap);
        Show(true);
        Assert.Same(_main, Focused);

        swap.Focus();
        _rows.Children.Clear(); // Planned again, with its rows made anew.
        _rows.Children.Add(new Button { Content = "Swap back" });
        (_sheet.IsVisible, _sheet.IsVisible) = (false, true);
        Settle();

        Assert.Equal("Swap back", Assert.IsType<Button>(Focused).Content);
        Show(false);
        Assert.Same(_opener, Focused);
        Show(true);
        Assert.Same(_main, Focused); // Asked afresh.
    }

    [AvaloniaFact]
    public void TheKeyThatOpenedIt_DoesNothingMore_UntilItIsLetGo()
    {
        _opener.Click += (_, _) => _sheet.IsVisible = true;

        for (var repeat = 0; repeat < 4; repeat++)
        {
            _window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Settle();
        }

        Assert.True(_sheet.IsVisible);
        Assert.Same(_main, Focused);
        Assert.Equal(0, _applied);

        _window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Press(PhysicalKey.Enter);
        Assert.Equal(1, _applied);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WhatWorks_HasTheFocusBackOnceDone_UnlessThePlayerWentElsewhere(bool wentElsewhere)
    {
        var done = new TaskCompletionSource();
        var plan = new Button { Content = "Plan", Command = new AsyncRelayCommand(() => done.Task) };
        var other = new Button { Content = "Other" };
        _rows.Children.AddRange([new Button { Content = "First" }, other, plan]);
        Show(true);

        plan.Focus();
        Press(PhysicalKey.Enter);
        Assert.Equal("First", Assert.IsType<Button>(Focused).Content); // It can't be pressed now, and keeps the keyboard in the sheet.
        if (wentElsewhere)
        {
            other.Focus();
        }

        done.SetResult();
        await HomeScenario.UntilAsync(() => plan.IsEffectivelyEnabled);
        Settle();
        Assert.Same(wentElsewhere ? other : plan, Focused);
    }

    [AvaloniaFact]
    public void WhatHasRunOut_DoesNotTakeTheFocusBack_WhenItCanBePressedAgain()
    {
        var left = 1;
        var next = new RelayCommand(() => left--, () => left > 0);
        var previous = new RelayCommand(() => left++);
        var (nextButton, previousButton) = (new Button { Content = "Next", Command = next }, new Button { Content = "Previous", Command = previous });
        _rows.Children.AddRange([previousButton, nextButton]);
        Show(true);
        nextButton.Focus();

        Press(PhysicalKey.Enter);
        next.NotifyCanExecuteChanged();
        Settle();
        Assert.Same(previousButton, Focused);

        Press(PhysicalKey.Enter);
        next.NotifyCanExecuteChanged();
        Settle();
        Assert.Same(previousButton, Focused); // Enter again goes on back, not forward.
    }

    [AvaloniaFact]
    public void OffForAWhile_ItHasTheFocusBackWhereItWas()
    {
        Show(true);
        _cancel.Focus();

        _sheet.IsEnabled = false;
        Settle();
        Assert.Null(Focused);

        _sheet.IsEnabled = true;
        Settle();
        Assert.Same(_cancel, Focused);
    }

    [AvaloniaFact]
    public void TheOneOpenedLast_IsOverTheRest_WhicheverComesFirst()
    {
        var other = new AskSheet { IsVisible = false, Content = new Button { Content = "Later in the window", HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch } };
        ((Panel)_window.Content!).Children.Add(other); // The window is made with a panel, above.
        other.IsVisible = true;
        Settle();

        Show(true);

        Assert.True(_sheet.ZIndex > other.ZIndex); // Drawn over it, and clicked first.
        Assert.Same(_main, Focused);
    }

    [AvaloniaFact]
    public void AClickBesideIt_ClosesOnlyOneAtTheSide_AndNotTheSecondOfTwo()
    {
        Show(true);
        Click(new Point(20, 200));
        Assert.Equal(0, _cancelled); // One in the middle has to be answered.

        _sheet.Classes.Add("side");
        Settle();
        var card = (Control)_sheet.Content!; // Made with a card, above.
        Click(card.TranslatePoint(new Point(2, card.Bounds.Height - 2), _window)!.Value); // Its own edge; it is in the window.
        Assert.Equal(0, _cancelled);

        Click(new Point(20, 200));
        Click(new Point(20, 200));
        Assert.Equal(1, _cancelled);
    }

    [AvaloniaFact]
    public void AScreenReader_FindsItByName()
    {
        Show(true);

        var peer = ControlAutomationPeer.CreatePeerForElement((Control)_sheet.Content!); // Made with a card, above.

        Assert.True(peer.IsControlElement());
        Assert.Equal(AutomationControlType.Pane, peer.GetAutomationControlType());
    }

    private void Show(bool isUp)
    {
        _sheet.IsVisible = isUp;
        Settle();
    }

    private void Press(PhysicalKey key)
    {
        _window.KeyPressQwerty(key, RawInputModifiers.None);
        _window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Settle();
    }

    private void Click(Point at)
    {
        _window.MouseDown(at, MouseButton.Left);
        _window.MouseUp(at, MouseButton.Left);
        Settle();
    }

    private void Settle()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}
