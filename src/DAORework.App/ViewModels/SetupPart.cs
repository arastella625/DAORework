namespace DAORework.App.ViewModels;

/// <summary>One of the tiles at the top of Mods (ADR-0026, ADR-0066 §3): what is on, and whether it is ready.</summary>
/// <param name="Title">*Add-ins*, *Override mods*, *Runs in the game* or *Where mods overlap*.</param>
/// <param name="Count">What is there, such as *3 on · 2 found in your game*.</param>
/// <param name="Status">*Ready*, or what needs a look, such as *1 overlap*.</param>
/// <param name="IsReady">Whether nothing about this kind needs a look.</param>
/// <param name="Target">Where the part opens from Home.</param>
/// <param name="Kind">The kind the part filters the Mods tab to.</param>
/// <param name="IsChecking">Whether the answer isn't known yet, so the part neither passes nor asks for a look.</param>
public sealed record SetupPart(string Title, string Count, string Status, bool IsReady, HomeTarget Target, ModKindFilter Kind, bool IsChecking = false)
{
    public bool NeedsALook => !IsReady && !IsChecking;

    /// <summary>Gets all it says, for a screen reader, which finds no words in a tile by itself.</summary>
    public string Name => $"{Title}, {Count}, {Status}";
}
