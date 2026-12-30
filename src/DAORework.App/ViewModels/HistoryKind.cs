namespace DAORework.App.ViewModels;

/// <summary>
/// What a change in History was made to (ADR-0066 §5), in the order of the tabs. Each kind undoes on its own: undoing a
/// mod leaves a fix made since then, and the saves, alone.
/// </summary>
public enum HistoryKind
{
    Mods,
    Fixes,
    Saves,
}
