using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;

namespace DAORework.App.Views;

/// <summary>
/// The cozy guide's card (ADR-0072 §4). Files dropped on its bookcase are added, as on Mods, and so is a download card
/// let go over it.
/// </summary>
public sealed partial class GuideCard : UserControl
{
    public GuideCard()
    {
        InitializeComponent();
        GuidePicture.AddHandler(DragDrop.DragOverEvent, OnDragOver);
        GuidePicture.AddHandler(DragDrop.DropEvent, OnDrop);
        GuideDownloads.AddHandler(PointerReleasedEvent, OnCardLetGo, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    private bool ShowsBookcase => DataContext is CozyGuideViewModel { ShowsAdd: true };

    private void OnDragOver(object? sender, DragEventArgs e) =>
        e.DragEffects = ShowsBookcase && e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        var paths = (e.DataTransfer.TryGetFiles() ?? []).Select(item => item.TryGetLocalPath()).OfType<string>().ToList();
        if (paths.Count > 0 && ShowsBookcase && DataContext is CozyGuideViewModel guide)
        {
            await guide.Shelf.DropAsync(paths);
        }
    }

    // A card holds the pointer while it's pressed, so it hears where it's let go: over the bookcase it's added, as pressing
    // it would. Let go over the card itself, the press is its own click.
    private void OnCardLetGo(object? sender, PointerReleasedEventArgs e)
    {
        var where = e.GetPosition(GuidePicture);
        if (ShowsBookcase && new Rect(GuidePicture.Bounds.Size).Contains(where) && DataContext is CozyGuideViewModel guide
            && (e.Source as Visual)?.FindAncestorOfType<Button>(includeSelf: true)?.DataContext is NewDownloadRow card)
        {
            guide.Downloads.AddCommand.Execute(card);
        }
    }
}
