namespace DAORework.Core.Mods.Combining;

/// <summary>
/// One entry of a copy of <c>chargenmorphcfg.xml</c> (ADR-0069): what it is, the section and groups it sits under, as
/// the file names them, and its <c>name</c>, or null when it has none.
/// </summary>
public sealed record ChargenMorphEntry(ChargenMorphKind Kind, string Section, IReadOnlyList<string> Groups, string? Name);
