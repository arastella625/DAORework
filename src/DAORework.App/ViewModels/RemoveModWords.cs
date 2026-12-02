namespace DAORework.App.ViewModels;

/// <summary>What the <i>Remove from Library</i> preview says (ADR-0039, P2.6-81). The space is said as a copy's is.</summary>
internal static class RemoveModWords
{
    public const string TurnedOffFirst = "It's on, so it's turned off first.";

    /// <summary>Said when the preview no longer fits at the press of the button, so the player reads it again before anything goes.</summary>
    public const string Changed = "Something changed since you opened this, so here it is again. Nothing was removed.";

    public static string Title(string name) => $"Remove {name} from your Library";

    /// <summary>A change it was part of can't be undone without it, whether or not it is on now.</summary>
    public static string Warning(bool recycled) => recycled
        ? "History can't go back to a time it was on until you put it back from the Recycle Bin, or add the same download again."
        : "Removing can't be undone. History can't go back to a time it was on, unless you add the same download again.";

    public static string Done(string name, long bytes, bool recycled) => $"Removed {name} from your Library. {KeepCopyWords.Space(bytes, recycled)}";
}
