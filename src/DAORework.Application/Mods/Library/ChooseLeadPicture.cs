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
        if (!(await _pictures.ReadAsync(modId, cancellationToken)).TryGetValue(out var entry, out var error))
        {
            return Result.Failure<LibraryEntry>(error);
        }

        var pictures = entry.Pictures ?? [];
        if (PictureOrder.WithLead(pictures, picture) is not { } ordered)
        {
            return Result.Failure<LibraryEntry>(new Error(DiagnosticCodes.ModPictureUnreadable, "That picture isn't one of this mod's any more.", "Open the mod again to see its pictures."));
        }

        return ordered.SequenceEqual(pictures) ? Result.Success(entry) : await _pictures.SaveAsync(modId, ordered, cancellationToken);
    }
}
