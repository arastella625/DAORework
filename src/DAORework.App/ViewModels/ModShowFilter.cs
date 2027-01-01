namespace DAORework.App.ViewModels;

/// <summary>Which mods the Mods tab's list shows: all, those on, those off, those that need a look, those found in the game, or add-ins that share a file.</summary>
public enum ModShowFilter
{
    All,
    On,
    Off,
    NeedsALook,
    Found,
    GameFolder,
    SharingAddIns,
}
