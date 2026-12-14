using DAORework.Core.Mods.Planning;

namespace DAORework.Application.Mods.Changes;

/// <param name="DocumentsDirectory">The documents folder the change is made in.</param>
/// <param name="Change">The change.</param>
/// <param name="InstallDirectory">The install folder, whose override the plan's warnings look at (P2.5-22), if known.</param>
public sealed record PlanModChangeRequest(string DocumentsDirectory, ModChange Change, string? InstallDirectory = null)
{
    /// <summary>Gets the official DLC entries the plan puts back in <c>AddIns.xml</c> (ADR-0028 §3).</summary>
    public IReadOnlyList<AddInsListChange> RestoredAddIns { get; init; } = [];

    /// <summary>Gets the options picked in this change's preview, for mods that come with options (ADR-0053 §5).</summary>
    public IReadOnlyList<ModPick> Picks { get; init; } = [];

    /// <summary>Gets the mods already on whose choices the preview shows, so a pick can be changed (ADR-0053 §7).</summary>
    public IReadOnlyList<string> Choosing { get; init; } = [];
}
