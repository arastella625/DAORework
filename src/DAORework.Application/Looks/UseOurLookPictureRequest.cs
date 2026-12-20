namespace DAORework.Application.Looks;

/// <summary>Gives the look <paramref name="LookId"/> a copy of <paramref name="Picture"/>, a picture DAORework carries itself.</summary>
public sealed record UseOurLookPictureRequest(string LookId, byte[] Picture);
