using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Threading;

namespace DAORework.App.Views;

public sealed partial class LastChangePanel : UserControl
{
    private readonly DispatcherTimer _everyMinute = new() { Interval = TimeSpan.FromMinutes(1) };

    public LastChangePanel()
    {
        InitializeComponent();
        _everyMinute.Tick += (_, _) => SayWhenAgain();
    }

    /// <summary>Says how long ago it was once more: the time itself doesn't change, so <i>Just now</i> stayed for as long as Home did.</summary>
    public void SayWhenAgain() => BindingOperations.GetBindingExpressionBase(LastChangeWhen, TextBlock.TextProperty)?.UpdateTarget();

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        SayWhenAgain();
        _everyMinute.Start();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _everyMinute.Stop();
        base.OnDetachedFromVisualTree(e);
    }
}
