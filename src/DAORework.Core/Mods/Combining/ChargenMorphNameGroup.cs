namespace DAORework.Core.Mods.Combining;

/// <summary>The names of one kind a mod adds for the same people, such as <i>Human and elf, female</i> (ADR-0069 §3).</summary>
public sealed record ChargenMorphNameGroup(string For, IReadOnlyList<string> Names)
{
    /// <summary>Gets the names as one line, in the file's order.</summary>
    public string Text => string.Join(", ", Names);
}
