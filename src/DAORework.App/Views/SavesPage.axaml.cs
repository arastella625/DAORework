using Avalonia;
using Avalonia.Controls;
using DAORework.App.ViewModels;

namespace DAORework.App.Views;

public sealed partial class SavesPage : UserControl
{
    public SavesPage()
    {
        InitializeComponent();
    }

    /// <summary>The tab puts the page in the window each time it's chosen: the saves are read again then, as a game may have saved since.</summary>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (DataContext is SavesPageViewModel { ProfileName: not null, IsBusy: false } saves)
        {
            saves.RefreshCommand.Execute(null);
        }
    }
}
