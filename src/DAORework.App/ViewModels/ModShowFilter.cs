namespace DAORework.App.ViewModels;

/// <summary>Which mods the Mods tab's list shows: all, those on, those off, those found in the game, or add-ins that share a file.</summary>
public enum ModShowFilter
{
    All,
    On,
    Off,
    Found,
    GameFolder,
    SharingAddIns,
}
