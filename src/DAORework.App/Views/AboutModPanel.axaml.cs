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
    private AboutModViewModel? _about;
    private bool _pickHadFocus;

    public AboutModPanel()
    {
        InitializeComponent();
        AddHandler(GotFocusEvent, NotePick, handledEventsToo: true);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_pictures is not null)
        {
            _pictures.PropertyChanged -= Refocus;
            _about!.Opened -= StartAtTheTop; // Set with the pictures, below.
        }

        _about = (DataContext as ModsTabViewModel)?.Library.About;
        _pictures = _about?.Pictures;
        if (_about is not null)
        {
            _about.Pictures.PropertyChanged += Refocus;
            _about.Opened += StartAtTheTop;
        }
    }

    // Only as the player moves: the pick can't be pressed while it works, and the sheet puts the focus elsewhere meanwhile.
    private void NotePick(object? sender, FocusChangedEventArgs e)
    {
        var isPick = e.Source is Button { Name: "ShowFirstButton" or "AddPictureButton" };
        _pickHadFocus = isPick || (_pickHadFocus && e.NavigationMethod == NavigationMethod.Unspecified);
    }

    private void StartAtTheTop(object? sender, EventArgs e) => AboutScroller.Offset = default;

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
