using DAORework.App.Controls;

namespace DAORework.App.Themes;

/// <summary>
/// The picture <i>Try ours</i> puts behind a look (MOCK-PASSES M7). For now it's the far trees of <i>Witch of the
/// Wilds</i>' backdrop (ADR-0058 §2), a finished piece the App already carries, until the owner makes one for this:
/// swapping it is <see cref="Mask"/> and <see cref="Size"/>. Its greys take the look's own colours (ADR-0017's tint).
/// </summary>
internal static class OurLookPicture
{
    public const string Mask = "backdrop-witch-far";
    public const int Size = HeaderScene.BandHeight;

    /// <returns>The picture's bytes, at twice its size, which is the larger copy the App carries.</returns>
    public static byte[] Read()
    {
        using var stream = Ornaments.OpenFile(Mask, Size, twice: true)
            ?? throw new InvalidOperationException($"The App doesn't carry {Mask}@{Size}@2x."); // Built in: a test opens it.
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
}
