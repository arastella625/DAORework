namespace DAORework.App.ViewModels;

/// <summary>
/// What a change in History was made to (ADR-0066 §5). Each kind undoes on its own: undoing a mod leaves a fix made
/// since then alone. Saves join once they can be put back (P2.11-17).
/// </summary>
public enum HistoryKind
{
    Mods,
    Fixes,
}
