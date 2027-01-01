namespace DAORework.Core.Common;

/// <summary>
/// The single source of truth for Dragon Age: Origins layout conventions (SDD §6, audit B1).
/// Pure path arithmetic: nothing here touches the disk.
/// </summary>
public static class GamePaths
{
    public const string GameExecutableFileName = "daorigins.exe";
    public const string LauncherExecutableFileName = "DAOriginsLauncher.exe";
    public const string BinShipDirectoryName = "bin_ship";
    public const string AddInsDirectoryName = "AddIns";

    /// <summary>The character creator's list of heads, hairs, beards and colours (ADR-0025); the game reads one copy.</summary>
    public const string ChargenMorphFileName = "chargenmorphcfg.xml";

    /// <summary>The folder of a character's saves, in the character's own folder.</summary>
    public const string SavesDirectoryName = "Saves";

    /// <summary>The save folder the game writes again at each quick save.</summary>
    public const string QuickSaveDirectoryName = "QuickSave";

    /// <summary>The save folder the game writes again each time it saves by itself.</summary>
    public const string AutoSaveDirectoryName = "AutoSave";

    /// <summary>What the folder of a save in a slot starts with, before its number.</summary>
    public const string SlotDirectoryPrefix = "Slot_";

    /// <summary>Where the game keeps user data, relative to the user's Documents folder.</summary>
    public static readonly string DocumentsRelativePath = Path.Combine("BioWare", "Dragon Age");

    /// <summary>Where the game executable lives, relative to the install directory.</summary>
    public static readonly string GameExecutableRelativePath = Path.Combine(BinShipDirectoryName, GameExecutableFileName);

    /// <summary>Where the game keeps its own archives, relative to the install directory.</summary>
    public static readonly string CoreDataRelativePath = Path.Combine("packages", "core", "data");

    /// <summary>Where loose override mods live, relative to the documents directory.</summary>
    public static readonly string OverrideRelativePath = Path.Combine("packages", "core", "override");

    /// <summary>Install locations to probe, relative to a Program Files directory.</summary>
    public static readonly IReadOnlyList<string> KnownInstallRelativePaths =
    [
        Path.Combine("Steam", "steamapps", "common", "Dragon Age Ultimate Edition"),
        Path.Combine("Steam", "steamapps", "common", "Dragon Age Origins"),
        Path.Combine("GOG Galaxy", "Games", "Dragon Age Origins"),
        Path.Combine("EA Games", "Dragon Age"),
        Path.Combine("Origin Games", "Dragon Age"),
    ];

    public static string GameExecutable(string installDirectory) => Path.Combine(installDirectory, GameExecutableRelativePath);

    public static string LauncherExecutable(string installDirectory) => Path.Combine(installDirectory, LauncherExecutableFileName);

    public static string DefaultDocumentsDirectory(string myDocumentsDirectory) => Path.Combine(myDocumentsDirectory, DocumentsRelativePath);

    public static string CoreDataDirectory(string installDirectory) => Path.Combine(installDirectory, CoreDataRelativePath);

    public static string OverrideDirectory(string documentsDirectory) => Path.Combine(documentsDirectory, OverrideRelativePath);

    public static string AddInsDirectory(string documentsDirectory) => Path.Combine(documentsDirectory, AddInsDirectoryName);

    /// <summary>The game's settings file, written on first launch.</summary>
    public static string SettingsFile(string documentsDirectory) => Path.Combine(documentsDirectory, "Settings", "DragonAge.ini");

    /// <summary>The list of installed add-ins (DLC and add-in mods) the game keeps.</summary>
    public static string AddInsListFile(string documentsDirectory) => Path.Combine(documentsDirectory, "Settings", "AddIns.xml");

    /// <summary>Where the game keeps every character's saves: <c>Characters\{name}\Saves\Slot_{n}\*.das</c>.</summary>
    public static string CharactersDirectory(string documentsDirectory) => Path.Combine(documentsDirectory, "Characters");
}
