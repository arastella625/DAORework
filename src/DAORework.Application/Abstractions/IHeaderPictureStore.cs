using DAORework.Core.Common;
using DAORework.Core.Headers;

namespace DAORework.Application.Abstractions;

/// <summary>
/// The app's own copy of the picture a player chose for the header (ADR-0065 §2). There is one; a picture that can't be
/// read, or is past a limit, leaves the one before it. The file chosen is only ever read.
/// </summary>
public interface IHeaderPictureStore
{
    /// <summary>Reads the file at <paramref name="sourcePath"/> and keeps a copy of it.</summary>
    /// <returns>The picture, or one of the <c>DAO_HEADER_PICTURE_</c> codes.</returns>
    Task<Result<HeaderPicture>> KeepAsync(string sourcePath, CancellationToken cancellationToken = default);

    /// <summary>Keeps a copy of a picture DAORework carries itself, given as its bytes, the same way.</summary>
    Task<Result<HeaderPicture>> KeepAsync(ReadOnlyMemory<byte> picture, CancellationToken cancellationToken = default);

    /// <returns>The copy kept, or <c>DAO_HEADER_PICTURE_UNREADABLE</c> when there is none.</returns>
    Task<Result<HeaderPicture>> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Writes a picture DAORework carries to the file a player chose, to open and paint over.</summary>
    /// <returns>Success, or <c>DAO_HEADER_STARTER_NOT_SAVED</c>.</returns>
    Task<Result> SaveCopyAsync(ReadOnlyMemory<byte> picture, string path, CancellationToken cancellationToken = default);
}
