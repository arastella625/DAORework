namespace DAORework.Core.Headers;

/// <summary>One layer of a player's own header.</summary>
/// <param name="Place">Where its name puts it.</param>
/// <param name="Frames">
/// Its picture in each frame, the whole canvas as RGBA with straight alpha, or null where it has none. Frames that look
/// the same share one picture.
/// </param>
public sealed record HeaderPictureLayer(HeaderLayerPlace Place, IReadOnlyList<ReadOnlyMemory<byte>?> Frames)
{
    /// <returns>Where a layer named <paramref name="name"/> goes, whatever its capitals.</returns>
    public static HeaderLayerPlace PlaceOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return name.Trim().ToUpperInvariant() switch
        {
            "GROUND" => HeaderLayerPlace.Ground,
            "FAR" => HeaderLayerPlace.Far,
            "NEAR" => HeaderLayerPlace.Near,
            "AIR" => HeaderLayerPlace.Air,
            _ => HeaderLayerPlace.Middle,
        };
    }
}
