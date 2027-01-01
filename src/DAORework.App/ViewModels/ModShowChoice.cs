using CommunityToolkit.Mvvm.ComponentModel;

namespace DAORework.App.ViewModels;

/// <summary>One line of <i>Show</i> on Mods, such as <i>Off (62)</i>.</summary>
public sealed partial class ModShowChoice(ModShowFilter filter) : ObservableObject
{
    public ModShowFilter Filter => filter;

    [ObservableProperty]
    public partial string Label { get; private set; } = string.Empty;

    private string Words => filter switch
    {
        ModShowFilter.On => "On",
        ModShowFilter.Off => "Off",
        ModShowFilter.NeedsALook => "Needs a look",
        ModShowFilter.Found => "Found in your game",
        ModShowFilter.GameFolder => "In your game folder",
        ModShowFilter.SharingAddIns => "Add-ins sharing files",
        _ => "All",
    };

    public void Count(int mods) => Label = $"{Words} ({mods})";

    /// <summary>What a screen reader says of it in the list.</summary>
    public override string ToString() => Label;
}
