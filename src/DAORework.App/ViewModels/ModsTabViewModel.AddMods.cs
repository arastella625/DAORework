namespace DAORework.App.ViewModels;

/// <content>The <i>Add mods</i> sheet's part of the Mods tab (ADR-0066 §3, M10).</content>
public sealed partial class ModsTabViewModel
{
    /// <summary>Gets the <i>Add mods</i> sheet: new downloads, ticked, and files from anywhere else.</summary>
    public AddModsViewModel AddMods { get; }

    // Ticked downloads go straight in, as the sheet has said what each one is; picked files are looked at first.
    private AddModsViewModel WireAddMods(AddModsViewModel addMods, LibraryViewModel library)
    {
        addMods.FoundInGame = FoundInGame;
        addMods.ImportAsync = library.ImportPathsAsync;
        addMods.ManageInGameAsync = ManageHeldAsync;
        addMods.PickFiles = library.ImportFileCommand;
        addMods.PickFolder = library.ImportFolderCommand;
        return addMods;
    }
}
