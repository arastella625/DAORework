using DAORework.Application.Fixes;
using DAORework.Core.Fixes;

namespace DAORework.App.ViewModels;

/// <summary>
/// A fix DAORework applied, on the Fixes tab (P2.5-06): in effect, or undone outside DAORework, which is what Steam's
/// <i>Verify integrity</i> or a game update does when it puts the original files back (ADR-0013). <see cref="Fix"/> is
/// the fix it's an entry of, or null for one DAORework doesn't know.
/// </summary>
public sealed record AppliedFixRow(string Title, bool InEffect, string State, string? Fix = null)
{
    private static readonly string[] _known = [FixIds.LargeAddressAware, FixIds.Dxvk];

    public static AppliedFixRow From(AppliedFix fix)
    {
        ArgumentNullException.ThrowIfNull(fix);
        var title = fix.Version is null ? fix.FixName : $"{fix.FixName} {fix.Version}";
        return new AppliedFixRow(
            title,
            fix.InEffect,
            fix.InEffect
                ? "In effect."
                : $"No longer in effect: {string.Join(", ", fix.NotInEffect)} changed outside DAORework since it was applied. Steam's Verify integrity or a game update does this when it puts the original files back; apply the fix again to restore it.",
            Array.Find(_known, known => FixIds.IsEntryOf(fix.LibraryId, known)));
    }
}
