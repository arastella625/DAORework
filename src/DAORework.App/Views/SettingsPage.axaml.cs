using Avalonia.Controls;

namespace DAORework.App.Views;

public sealed partial class SettingsPage : UserControl
{
    public SettingsPage()
    {
        InitializeComponent();
        SettingsRail.SelectionChanged += (_, _) => SettingsShown.Offset = default; // Each part opens at its top.
    }
}
