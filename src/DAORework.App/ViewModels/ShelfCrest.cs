namespace DAORework.App.ViewModels;

/// <summary>
/// A mod on the guide's <i>Turn them on</i> (ADR-0072 §4): its kind's crest, its switch, and whether it lifts, which it does once,
/// as it's turned on while the guide watches.
/// </summary>
public sealed record ShelfCrest(LibraryModRow Row, bool Lifts)
{
    public string Title => Row.Title;

    public bool IsOn => Row.IsActive;
}
