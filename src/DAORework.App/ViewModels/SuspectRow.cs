namespace DAORework.App.ViewModels;

/// <summary>Where a mod stands in this round of <i>Find the problem mod</i> (M4).</summary>
public enum SuspectState
{
    /// <summary>Still on, and could still be the cause.</summary>
    On,

    /// <summary>Turned off this round, and could still be the cause.</summary>
    Off,

    /// <summary>Ruled out by an earlier answer.</summary>
    Cleared,
}

/// <summary>A mod the search is testing, shown as its picture: lit, dark, or faint with a tick (M4).</summary>
public sealed record SuspectRow(LibraryModRow Mod, SuspectState State)
{
    public bool IsOn => State == SuspectState.On;

    public bool IsOff => State == SuspectState.Off;

    public bool IsCleared => State == SuspectState.Cleared;

    /// <summary>Gets what a screen reader and the tooltip say, as the picture alone says nothing.</summary>
    public string Says => $"{Mod.Title}, {Words(State)}";

    public static string Words(SuspectState state) => state switch
    {
        SuspectState.On => "still on",
        SuspectState.Off => "off this round",
        _ => "ruled out",
    };
}
