using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using Xunit;
using static DAORework.App.Tests.ArrangeScenario;

namespace DAORework.App.Tests;

/// <summary>What the review of <i>Arrange</i> found (PR #399): every button shows a change, and the keyboard goes only where it should.</summary>
public sealed class ArrangeKeepsUpTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ArrangeScenario _arrange;

    public ArrangeKeepsUpTests()
    {
        _arrange = new ArrangeScenario(new ModsTabScenario(_host));
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task ToTopAndToBottom_StopAtTheFirstAndLastModListed()
    {
        var (_, arrange) = await _arrange.OpenAsync();
        var order = arrange.LoadOrder;
        await arrange.MoveUpCommand.ExecuteAsync(arrange.Shown[1]); // Blue Hair, Red Hair, then Lips, not listed.

        await arrange.MoveToBottomCommand.ExecuteAsync(arrange.Shown[1]); // Already the last listed: past Lips shows nothing.
        Assert.Equal(["1. Blue Hair", "2. Red Hair", "3. Lips"], Labels(order));

        await arrange.MoveToBottomCommand.ExecuteAsync(arrange.Shown[0]);
        Assert.Equal(["1. Red Hair", "2. Blue Hair", "3. Lips"], Labels(order));

        await order.ResetCommand.ExecuteAsync(null);
        await arrange.MoveDownCommand.ExecuteAsync(arrange.Shown[0]); // Lips, then Blue Hair, Red Hair.
        await arrange.MoveToTopCommand.ExecuteAsync(arrange.Shown[0]); // Already the first listed.
        Assert.Equal(["1. Lips", "2. Blue Hair", "3. Red Hair"], Labels(order));

        await arrange.MoveToTopCommand.ExecuteAsync(arrange.Shown[1]);
        Assert.Equal(["1. Lips", "2. Red Hair", "3. Blue Hair"], Labels(order));
    }

    [AvaloniaFact]
    public async Task AfterAMove_TheKeyboardIsLeftWhereThePlayerPutItSince()
    {
        var (window, arrange) = await _arrange.OpenAsync();
        var up = Buttons(window, "MoveUpButton")[1];
        up.Focus(NavigationMethod.Tab);
        up.Command!.Execute(up.CommandParameter);
        await Settle(window, () => arrange.LoadOrder.IsReordered);

        var done = Named<Button>(window, "DoneArrangingButton");
        done.Focus(NavigationMethod.Tab);
        await arrange.LoadOrder.ResetCommand.ExecuteAsync(null); // The rows are built again.
        await Settle(window, () => !arrange.LoadOrder.IsReordered);

        Assert.Same(done, Focused(window));
    }

    [AvaloniaFact]
    public async Task AClickOnAMoveButton_LeavesNoKeyboardRing()
    {
        var (window, arrange) = await _arrange.OpenAsync();
        window.CaptureRenderedFrame(); // A click finds what was drawn last.
        var up = Buttons(window, "MoveUpButton")[1];
        var middle = up.TranslatePoint(new Point(up.Bounds.Width / 2, up.Bounds.Height / 2), window)!.Value;

        window.MouseDown(middle, MouseButton.Left);
        window.MouseUp(middle, MouseButton.Left);
        await Settle(window, () => arrange.LoadOrder.IsReordered);

        var now = Assert.IsType<Button>(Focused(window));
        Assert.Equal("Blue Hair", ((ArrangeRow)now.DataContext!).Name);
        Assert.DoesNotContain(":focus-visible", now.Classes);
    }

    [AvaloniaFact]
    public async Task ALongNameThatWins_WrapsWithinTheCard()
    {
        var name = string.Join(" ", Enumerable.Repeat("Very Long Hair", 10));
        var (window, _) = await _arrange.OpenAsync(name);

        var winner = Named<TextBlock>(window, "Winner");
        var card = winner.FindAncestorOfType<LoadOrderPanel>()!;
        Assert.Equal($"{name} wins", winner.Text);
        Assert.True(winner.TranslatePoint(new Point(winner.Bounds.Width, 0), card)!.Value.X <= card.Bounds.Width);
    }

    private static List<string> Labels(LoadOrderViewModel order) => [.. order.Order.Select(r => r.Label)];
}
