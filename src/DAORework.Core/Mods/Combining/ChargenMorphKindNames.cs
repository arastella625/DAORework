namespace DAORework.Core.Mods.Combining;

/// <summary>
/// Every name of one kind a mod adds (ADR-0069 §4): its heading is the count the row uses, <i>12 hairstyles</i>, and
/// its groups say who each name is for.
/// </summary>
public sealed record ChargenMorphKindNames(ChargenMorphKind Kind, string Heading, IReadOnlyList<ChargenMorphNameGroup> Groups);
