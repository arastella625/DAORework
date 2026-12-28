using DAORework.Core.Common;
using DAORework.Core.Diagnostics;

namespace DAORework.Application.Saves;

/// <summary>What can stop a put-back, or a backup, in a player's words (ADR-0068). Each says that nothing was changed, or how to go on.</summary>
internal static class PutBackErrors
{
    public static Error GameRunning { get; } = new(
        DiagnosticCodes.SavePutBackGameRunning,
        "Couldn't put the saves back: the game is running.",
        "Close it, then try again.");

    public static Error Unfinished { get; } = new(
        DiagnosticCodes.SavePutBackUnfinished,
        "Putting saves back didn't finish, so nothing else can be done with your saves yet.",
        "On Saves, finish putting them back, or put back the saves you had before.");

    public static Error CantTell { get; } = new(
        DiagnosticCodes.SavePutBackUnfinished,
        "DAORework can't tell how far putting your saves back got, so they may be a mix of old and new.",
        "On Saves, choose Keep my saves as they are.");

    public static Error Busy { get; } = new(
        DiagnosticCodes.SavesBusy,
        "DAORework is already backing up these saves, or putting some back.",
        "Let it finish, then try again.");

    public static Error FolderChanged { get; } = new(
        DiagnosticCodes.SavePutBackChanged,
        "Your documents folder was changed just now, so nothing was done.",
        "Try again.");

    public static Error NothingUnfinished { get; } = new(
        DiagnosticCodes.SavePutBackUnfinished,
        "There's nothing to settle: no put-back of your saves stopped part way.");

    public static Error Changed { get; } = new(
        DiagnosticCodes.SavePutBackChanged,
        "Your saves have changed since you looked, so nothing was put back.",
        "Look again, then put them back.");

    public static Error NoSavesFolder { get; } = new(
        DiagnosticCodes.SavePutBackFailed,
        "DAORework doesn't know where your saves are.",
        "Choose your documents folder in Settings, under Game folders.");

    public static Error NoRoom { get; } = new(
        DiagnosticCodes.SavePutBackFailed,
        "Couldn't put the saves back: there isn't enough free space for them and a backup of the ones you have now.",
        "Make some room, then try again.");

    public static Error BackupRemoved { get; } = new(
        DiagnosticCodes.SavePutBackFailed,
        "This can't be undone any more: the backup those saves came from was removed.",
        "The saves you had before it are still in Saves, as a backup of their own.");

    public static Error Unreadable(string cause) => new(
        DiagnosticCodes.SavesUnreadable,
        "Couldn't put the saves back: the ones you have now couldn't all be read.",
        "Check that your documents folder is there, then try again.")
    {
        Cause = cause,
    };

    public static Error BackupFirst(Error why) => new(
        why.Code,
        "Couldn't back up the saves you have now, so nothing was put back.",
        "Try again, and if it keeps happening, save a support bundle in Settings.")
    {
        Cause = why.Message,
    };

    /// <summary>What stands in the way of anything else while <paramref name="unfinished"/> isn't settled.</summary>
    public static Error StoppedBy(UnfinishedPutBack unfinished) => unfinished switch
    {
        { Journal: null } => CantTell,
        { IsElsewhere: true, Journal.SavesFolder: var folder } => new(
            DiagnosticCodes.SavePutBackUnfinished,
            "Putting saves back didn't finish, and it was in another folder than the one your saves are in now.",
            "Choose that documents folder again in Settings to finish it, or on Saves choose Keep my saves as they are.")
        {
            Cause = $"It was writing {folder}",
        },
        _ => Unfinished,
    };

    /// <summary>A save on the way that a put-back could never replace, found before anything is written.</summary>
    public static Error InTheWay(string message, string recommendation, string path) => new(DiagnosticCodes.SavePutBackFailed, $"Couldn't put the saves back: {message}", recommendation)
    {
        Cause = path,
    };

    /// <summary>Your saves folder, or DAORework's own, couldn't be looked at.</summary>
    public static Error CantLook(string cause) => new(
        DiagnosticCodes.SavesUnreadable,
        "Your saves folder couldn't be read, so nothing was done.",
        "Check that your documents folder is there, then try again.")
    {
        Cause = cause,
    };
}
