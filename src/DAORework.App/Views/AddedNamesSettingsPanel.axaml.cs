using Avalonia.Controls;

namespace DAORework.App.Views;

/// <summary>Settings' choice between tidied names and the mod's own, for what mods add (ADR-0069 §2).</summary>
public sealed partial class AddedNamesSettingsPanel : UserControl
{
    public AddedNamesSettingsPanel()
    {
        InitializeComponent();
    }
}
