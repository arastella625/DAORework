using DAORework.Core.Mods.Planning;

namespace DAORework.Core.Mods.Library;

/// <summary>Removing one mod from the Library, whether or not it has copies (ADR-0039, P2.6-81).</summary>
public sealed record RemoveModPlan(LibraryEntry Removing)
{
    /// <summary>Gets the space the mod takes up.</summary>
    public long BytesFreed => Removing.SizeBytes;

    /// <summary>Gets what stops it.</summary>
    public IReadOnlyList<PlanProblem> Problems { get; init; } = [];

    /// <summary>Gets the selected folder's order without the mod when it is on there, or null when nothing in the game changes.</summary>
    public IReadOnlyList<string>? TurnedOffOrder { get; init; }
}
