using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;

namespace DAORework.Application.Mods.Library;

/// <summary>
/// The player picks which of a mod's pictures leads (ADR-0049 §4, P2.10-04): it stands on the mod's row, its card and
/// its page. A picture already leading is left as it is, with nothing saved.
/// </summary>
public sealed class ChooseLeadPicture
{
    private readonly ILibraryPictures _pictures;

    public ChooseLeadPicture(ILibraryPictures pictures)
    {
        _pictures = pictures;
    }

    public async Task<Result<LibraryEntry>> ExecuteAsync(string modId, string picture, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modId);
        ArgumentException.ThrowIfNullOrWhiteSpace(picture);
        var known = true;
        var result = await _pictures.ChangeAsync(
            modId,
            pictures =>
            {
                var ordered = PictureOrder.WithLead(pictures, picture);
                known = ordered is not null;
                return ordered;
            },
            cancellationToken);
        return result.IsFailure || known
            ? result
            : Result.Failure<LibraryEntry>(new Error(DiagnosticCodes.ModPictureUnreadable, "That picture isn't one of this mod's any more.", "Open the mod again to see its pictures."));
    }
}
