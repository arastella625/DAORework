using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using DAORework.App.Controls;
using DAORework.App.Themes;
using DAORework.App.ViewModels;

namespace DAORework.App.Views;

public sealed partial class HistoryPage : UserControl
{
    public HistoryPage()
    {
        InitializeComponent();
    }

    /// <summary>
    /// The bars are seen to lift only while the page is in the window, with motion on and in a look with ornaments, as
    /// the doors' clips play only then (ADR-0057). Otherwise the undo isn't kept waiting.
    /// </summary>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is HistoryViewModel history)
        {
            history.MayLift = MayLift;
        }
    }

    /// <summary>Each time it's shown, so that a change made yesterday no longer says <i>Today</i>.</summary>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        (DataContext as HistoryViewModel)?.Refresh();
    }

    private bool MayLift() =>
        IsEffectivelyVisible && TopLevel.GetTopLevel(this) is not null && Motion.GetIsOn(this)
        && this.TryFindResource(GildedResources.OrnamentOpacity, ActualThemeVariant, out var ornament) && ornament is > 0d;

    // Pointing at an undo, or reaching it by keyboard, lights every change it goes with (M6).
    private void OnPointed(object? sender, RoutedEventArgs e) =>
        (DataContext as HistoryViewModel)?.Light((sender as Control)?.DataContext as HistoryRow);

    private void OnLeft(object? sender, RoutedEventArgs e) => (DataContext as HistoryViewModel)?.Light(null);
}
