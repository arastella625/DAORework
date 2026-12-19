using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using DAORework.App.ViewModels;

namespace DAORework.App.Views;

public sealed partial class AboutModPanel : UserControl
{
    private ModPicturesViewModel? _pictures;
    private bool _pickHadFocus;

    public AboutModPanel()
    {
        InitializeComponent();
        AddHandler(GotFocusEvent, (_, e) => _pickHadFocus = e.Source is Button { Name: "ShowFirstButton" or "AddPictureButton" }, handledEventsToo: true);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_pictures is not null)
        {
            _pictures.PropertyChanged -= Refocus;
        }

        _pictures = (DataContext as ModsTabViewModel)?.Library.About.Pictures;
        if (_pictures is not null)
        {
            _pictures.PropertyChanged += Refocus;
        }
    }

    // Picking or adding a picture reads the Library again, which makes the small pictures anew and takes away the button
    // that had the focus: the lead picture gets it, or Add a picture while they are being made (ADR-0016).
    private void Refocus(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ModPicturesViewModel.More) || !_pickHadFocus)
        {
            return;
        }

        Dispatcher.UIThread.Post(
            () =>
            {
                var lead = this.GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "ShowFirstButton" && b.DataContext is ModPictureThumb { IsLead: true });
                (lead ?? this.FindControl<Button>("AddPictureButton"))?.Focus(NavigationMethod.Tab);
            },
            DispatcherPriority.Background);
    }
}
