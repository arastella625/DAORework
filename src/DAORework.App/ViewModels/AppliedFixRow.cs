using DAORework.Application.Fixes;
using DAORework.Core.Fixes;

namespace DAORework.App.ViewModels;

/// <summary>
/// A fix DAORework applied, on the Fixes tab (P2.5-06): in effect, or undone outside DAORework, which is what Steam's
/// <i>Verify integrity</i> or a game update does when it puts the original files back (ADR-0013). <see cref="Fix"/> is
/// the fix it's an entry of, or null for one DAORework doesn't know. <see cref="Replaced"/> says another file is in the
/// place of one it had put there, which DAORework doesn't replace.
/// </summary>
public sealed record AppliedFixRow(string Title, bool InEffect, string? Fix, bool Replaced = false)
{
    public static AppliedFixRow From(AppliedFix fix)
    {
        ArgumentNullException.ThrowIfNull(fix);
        return new AppliedFixRow(fix.Version is null ? fix.FixName : $"{fix.FixName} {fix.Version}", fix.InEffect, FixIds.KnownFixOf(fix.LibraryId), fix.Replaced);
    }
}
