namespace DAORework.Core.Mods.Combining;

/// <summary>
/// Every name of one kind a mod adds (ADR-0069 §4): its heading is the count the row uses, <i>12 hairstyles</i>, and
/// its groups say who each name is for. Past the first groups shown, the rest are one line that says how many names.
/// </summary>
public sealed record ChargenMorphKindNames(ChargenMorphKind Kind, string Heading, IReadOnlyList<ChargenMorphNameGroup> Groups)
{
    /// <summary>Gets how many names are in the groups past those shown.</summary>
    public int More { get; init; }

    /// <summary>Gets the line after the groups shown, <i>And 40 more names</i>, or null when every group is shown.</summary>
    public string? MoreText => More > 0 ? $"And {More} more names" : null;
}
