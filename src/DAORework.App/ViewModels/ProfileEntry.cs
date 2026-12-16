namespace DAORework.App.ViewModels;

/// <summary>A line of the header's profile menu: a profile, or its last one, <i>New profile…</i> (ADR-0066 §1).</summary>
/// <param name="Name">What the menu says, and a screen reader with it.</param>
/// <param name="IsNew">Whether it makes a profile instead of being one; a profile may have the same words for a name.</param>
public sealed record ProfileEntry(string Name, bool IsNew = false)
{
    public static ProfileEntry New { get; } = new("New profile…", IsNew: true);

    public override string ToString() => Name;
}
