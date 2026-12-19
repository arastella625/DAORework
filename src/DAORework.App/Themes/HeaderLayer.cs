using Avalonia.Media;

namespace DAORework.App.Themes;

/// <summary>One layer of a look's backdrop (ADR-0058 §2): a mask tile, the colour it is drawn in, and how it drifts.</summary>
/// <param name="Mask">The mask's name in <c>Assets/Ornaments</c>, without its size.</param>
/// <param name="Tint">The look's own colour for it.</param>
/// <param name="Strength">How strongly it is drawn over the header's surface, 0 to 1.</param>
/// <param name="Drift">How far it slides in a second, in device-independent pixels: left and up are negative.</param>
/// <param name="Fade">Where the tile, or for a layer that rises the band, fades out.</param>
public sealed record HeaderLayer(string Mask, Color Tint, double Strength, Avalonia.Vector Drift, HeaderFade Fade)
{
    /// <summary>Gets a value indicating whether it also moves upward, as embers do, so it repeats that way too.</summary>
    public bool Rises => Drift.Y != 0;
}
