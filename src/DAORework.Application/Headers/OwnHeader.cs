using DAORework.Core.Headers;

namespace DAORework.Application.Headers;

/// <summary>A player's own header.</summary>
/// <param name="Picture">The picture to draw.</param>
/// <param name="Name">What its file was called when it was chosen.</param>
public sealed record OwnHeader(HeaderPicture Picture, string Name);
