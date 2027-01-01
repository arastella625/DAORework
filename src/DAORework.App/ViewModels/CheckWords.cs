using DAORework.Core.Diagnostics;
using static DAORework.Core.Diagnostics.DiagnosticCodes;

namespace DAORework.App.ViewModels;

/// <summary>
/// What the window says for each thing the check finds (MOCK-PASSES M7, docs/VOICE.md): plain words about the player's
/// game, with no paths, file names or codes, which stay in the check's own words under <i>Details</i>. The command line
/// keeps those own words (VOICE: <i>The command line</i>). Only the codes in <see cref="InTheirOwnWords"/>, already
/// written for players, are said in their own words; a test holds every code the check can find to one or the other.
/// </summary>
public static class CheckWords
{
    private const string CheckAgain = "Make sure the game isn't running, then press Check again.";
    private const string FindThemAgain = "If you moved it, press Find them again in Game folders, or choose it there.";

    private static readonly Dictionary<string, (string Says, string? Advice)> _words = new(StringComparer.Ordinal)
    {
        // What needs a look.
        [ConfigUnreadable] = ("The game's settings file couldn't be read.", CheckAgain),
        [ConfigResolutionSuspicious] = ("The game is set to an unusual screen size.", "If the game starts with a black or tiny window, delete its Settings folder and the game makes a new one."),
        [DlcListUnreadable] = ("The game's list of add-ins couldn't be read.", CheckAgain),
        [DocumentsDirectoryNotFound] = ("The game's folder in your documents isn't there yet.", "The game makes it the first time it starts. If yours is somewhere else, choose it in Game folders."),
        [DocumentsDirectoryElsewhere] = ("There's another Dragon Age folder in your documents.", "If your saves and mods are in that one, choose it in Game folders."),
        [DocumentsOneDriveRedirected] = ("OneDrive keeps your game's folder in your documents.", "If the game can't save or doesn't see your mods, set that folder to Always keep on this device in OneDrive."),
        [DocumentsNotTheGames] = ("The game reads mods from another folder, so the mods you turn on don't reach it.", "Choose the game's own folder in Game folders, or move your saves and mods into it."),
        [GameExecutableMissing] = ("DAORework doesn't know where the game is yet.", "Press Find them again in Game folders, or choose your game folder there."),
        [GameExecutableNotFound] = ("The game isn't where DAORework last found it.", FindThemAgain),
        [InstallDirectoryMissing] = ("DAORework doesn't know where your game folder is yet.", "Press Find them again in Game folders, or choose it there."),
        [InstallDirectoryNotFound] = ("Your game folder isn't where DAORework last found it.", FindThemAgain),
        [InstallOverrideShared] = ("The same file is in two places the game reads mods from, so the game uses only one of them.", "Keep one: remove the other, or move the game folder's one into your documents and manage it on Mods."),
        [LargeAddressAwareDisabled] = ("Your game can use only 2 GB of memory, so it can crash with big mods or long sessions.", "Turn on the 4 GB patch on Fixes. It can be undone."),
        [LargeAddressAwareUnreadable] = ("DAORework couldn't check the 4 GB patch.", CheckAgain),
        [KnownItemUnreadable] = ("DAORework couldn't tell whether a fix it knows about is installed.", CheckAgain),
        [KnownItemWrongArchitecture] = ("A fix in your game folder is the wrong build for the game, so the game won't start.", "Replace it with the 32-bit build of the same fix."),
        [CatalogInvalid] = ("DAORework's list of the fixes it knows about couldn't be read.", "Download DAORework again. If it still says so, report a bug."),
        [AddInsListUnreadable] = ("DAORework couldn't look through your add-ins to compare them.", CheckAgain),
        [AddInsArchiveUnreadable] = ("Some add-ins couldn't be opened, so they weren't compared with the others.", "They may be damaged: download them again and reinstall them."),
        [InstallOverrideUnreadable] = ("DAORework couldn't look in your game folder's own mods folder.", CheckAgain),
        [ModRecordUnreadable] = ("DAORework couldn't read its list of what it put in your game folder.", CheckAgain),
        [LauncherExecutableNotFound] = ("The game's launcher isn't where DAORework last found it.", "It matters only if Play starts the launcher. Choose it again in Game folders."),
        [LauncherExecutableMissing] = ("Play is set to start the launcher, but DAORework doesn't know where it is.", "Choose what Play starts in Game folders."),
        [OverrideDirectoryNotFound] = ("There's no folder for override mods yet.", "That's as it should be until you turn one on."),
        [AddInsDirectoryNotFound] = ("There's no folder for add-ins yet.", "That's as it should be until you turn one on."),
        [DirectXRuntimeMissing] = ("Part of DirectX that the game needs isn't installed.", "Install the DirectX End-User Runtime from Microsoft, or run the installer that came with the game."),
        [VcRedistMissing] = ("A Microsoft library the game needs isn't installed.", "Install the Visual C++ 2005 Redistributable (x86) from Microsoft, or run the game's own installer once."),
        [ProtonPrefixMissing] = ("Steam hasn't set the game up on this computer yet.", "Start the game once from Steam, then press Check again."),
        [SavesEmptyFile] = ("A save is empty, so it can't be loaded.", "The game didn't finish writing it. Load an earlier save instead."),
        [SavesMany] = ("You have a lot of saves, which makes the load screen slow.", "Back up the old ones, then delete them."),
        [SteamExecutablePatched] = ("Steam won't start the game, because the 4 GB patch changed it.", "Turn off the 4 GB patch on Fixes, or have Steam check the game's files."),

        // What's fine.
        [ProfileValid] = ("Play has what it needs to start the game.", null),
        [ConfigNotFound] = ("The game hasn't made its settings file yet. It does the first time it starts.", null),
        [ConfigFound] = ("The game's settings file is there.", null),
        [DlcNone] = ("No add-ins are installed yet.", null),
        [DlcFound] = ("The game knows about your add-ins.", null),
        [InstallOverrideFiles] = ("Your game folder has mods of its own, which DAORework leaves alone.", null),
        [KnownItemsNone] = ("None of the fixes DAORework knows about are installed.", null),
        [KnownItemsFound] = ("Fixes and mods DAORework knows about are installed.", null),
        [KnownItemUnrecognized] = ("A file in your game folder has the name of a fix DAORework knows, but it's another file.", null),
        [LargeAddressAwareEnabled] = ("Your game can use 4 GB of memory.", null),
        [OverrideDirectoryFound] = ("The folder for override mods is there.", null),
        [AddInsDirectoryFound] = ("The folder for add-ins is there.", null),
        [PrerequisitesNotChecked] = ("What the game needs from Windows is checked only on Windows.", null),
        [DirectXRuntimeFound] = ("DirectX is installed.", null),
        [VcRedistFound] = ("The Microsoft library the game needs is installed.", null),
        [SavesNone] = ("No saves yet.", null),
        [SavesFound] = ("Your saves are where the game keeps them.", null),
        [SteamExecutableProtected] = ("Steam's copy of the game is protected, so the 4 GB patch stays off it.", null),
    };

    /// <summary>Gets the codes whose own words are written for players and name only mods, so they're said as they are.</summary>
    public static IReadOnlySet<string> InTheirOwnWords { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        AddInsShareFile, KnownItemConflict, KnownItemSuggested,
    };

    /// <returns>The window's words for <paramref name="issue"/>, or null to say it in its own.</returns>
    public static (string Says, string? Advice)? For(DiagnosticIssue issue)
    {
        ArgumentNullException.ThrowIfNull(issue);
        if (issue.Code == InstallProgramFound)
        {
            // One code, two findings: the programs, or a folder that couldn't be looked in, which is the warning.
            return issue.Severity == DiagnosticSeverity.Info
                ? ("Some programs in your game folder start with the game. DAORework didn't put them there, and leaves them alone.", null)
                : ("DAORework couldn't look in your game's program folder.", CheckAgain);
        }

        return _words.TryGetValue(issue.Code, out var words) ? words : null;
    }
}
