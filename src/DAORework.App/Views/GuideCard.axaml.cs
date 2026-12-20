using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using DAORework.App.ViewModels;

namespace DAORework.App.Views;

/// <summary>The cozy guide's card (ADR-0072 §4). Files dropped on its bookcase are added, as on Mods.</summary>
public sealed partial class GuideCard : UserControl
{
    public GuideCard()
    {
        InitializeComponent();
        GuidePicture.AddHandler(DragDrop.DragOverEvent, OnDragOver);
        GuidePicture.AddHandler(DragDrop.DropEvent, OnDrop);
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
}
