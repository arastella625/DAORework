using DAORework.Core.Mods.Combining;

namespace DAORework.App.ViewModels;

/// <summary>What one mod with options adds to character creation, by name, under its choices (ADR-0069 §5).</summary>
public sealed record OptionModAdded(string ModId, string Title, IReadOnlyList<ChargenMorphKindNames> Kinds);
