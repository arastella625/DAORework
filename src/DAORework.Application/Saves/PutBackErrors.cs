using DAORework.Core.Common;
using DAORework.Core.Diagnostics;

namespace DAORework.Application.Saves;

/// <summary>What can stop a put-back, in a player's words (ADR-0068). Each says that nothing was changed, or how to go on.</summary>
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

    public static Error NothingUnfinished { get; } = new(
        DiagnosticCodes.SavePutBackUnfinished,
        "There's nothing to settle: no put-back of your saves stopped part way.");

    public static Error Changed { get; } = new(
        DiagnosticCodes.SavePutBackChanged,
        "Your saves have changed since you looked, so nothing was put back.",
        "Look again, then put them back.");

    public static Error NoSavesFolder { get; } = new(
        DiagnosticCodes.SavePutBackFailed,
        "Couldn't put the saves back: DAORework doesn't know where your saves are.",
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

    public static Error StoppedPartWay(Error why) => new(
        why.Code,
        $"Putting saves back didn't finish. {why.Message}",
        "Nothing is lost: finish putting them back, or put back the saves you had before.")
    {
        Cause = why.Cause,
    };
}
