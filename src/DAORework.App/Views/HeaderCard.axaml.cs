using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using DAORework.App.ViewModels;

namespace DAORework.App.Views;

public sealed partial class HeaderCard : UserControl
{
    public HeaderCard()
    {
        InitializeComponent();
        OwnHeaderRow.AddHandler(DragDrop.DragOverEvent, OnDragOver);
        OwnHeaderRow.AddHandler(DragDrop.DropEvent, OnDrop);
    }

    private void OnDragOver(object? sender, DragEventArgs e) =>
        e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        if (DataContext is OwnHeaderViewModel header && e.DataTransfer.TryGetFiles()?.FirstOrDefault()?.TryGetLocalPath() is { } path)
        {
            await header.UseAsync(path);
        }
    }
}
