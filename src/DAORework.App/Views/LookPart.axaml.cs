using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using DAORework.App.ViewModels;

namespace DAORework.App.Views;

public sealed partial class LookPart : UserControl
{
    private LookListViewModel? _looks;

    public LookPart()
    {
        InitializeComponent();
        LookTiles.DataContextChanged += (_, _) => Follow(LookTiles.DataContext as LookListViewModel);
    }

    private void Follow(LookListViewModel? looks)
    {
        if (_looks is not null)
        {
            _looks.MakeYourOwnCommand.PropertyChanged -= KeepTheKeyboard;
        }

        _looks = looks;
        if (looks is not null)
        {
            looks.MakeYourOwnCommand.PropertyChanged += KeepTheKeyboard;
        }
    }

    // Make your own is off while the look is made, so the sheet can't give it the keyboard back: the new look's tile,
    // the one that's on, takes it. After Cancel the button has it already, and keeps it.
    private void KeepTheKeyboard(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IAsyncRelayCommand.IsRunning) && _looks is { MakeYourOwnCommand.IsRunning: false } looks)
        {
            Dispatcher.UIThread.Post(() => FocusTile(looks.WornId), DispatcherPriority.Background);
        }
    }

    private void FocusTile(string? id)
    {
        if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is null)
        {
            LookTiles.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(button => button.Name == "LookTile" && button.DataContext is LookTile tile && tile.Id == id)?.Focus(NavigationMethod.Tab);
        }
    }
}
