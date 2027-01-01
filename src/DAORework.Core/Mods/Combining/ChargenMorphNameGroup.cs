namespace DAORework.Core.Mods.Combining;

/// <summary>
/// The names of one kind a mod adds for the same people, such as <i>Human and elf, female</i> (ADR-0069 §3), with how
/// many more there are past the ones shown.
/// </summary>
public sealed record ChargenMorphNameGroup(string For, IReadOnlyList<string> Names, int More = 0)
{
    /// <summary>Gets the same names tidied (ADR-0069 §2), in the same order; the names as written when none were given.</summary>
    public IReadOnlyList<string> Tidied { get => field ?? Names; init; }

    /// <summary>Gets the tidied names as one line, as <see cref="Text"/> says the names as written.</summary>
    public string TidiedText => Line(Tidied);

    /// <summary>Gets the names as one line, in the file's order, ending <i>and 40 more</i> when some aren't shown.</summary>
    public string Text => Line(Names);

    private string Line(IReadOnlyList<string> names) => string.Join(", ", names) + (More > 0 ? $", and {More} more" : string.Empty);
}
