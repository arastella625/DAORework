using Avalonia.Controls;
using Avalonia.Media;
using DAORework.Core.Looks;

namespace DAORework.App.Themes;

/// <summary>
/// How the window blends a look's picture behind the pages (ADR-0017): tinted towards the look's background and accent,
/// filling or fitting the window, blurred, and under a veil of the look's background no thinner than its floor. The
/// window (<see cref="LookPresenter"/>) and each look's tile (<see cref="LookTiles"/>) both draw it from here.
/// </summary>
internal sealed record LookPictureBlend(LookColor Background, LookColor Accent, int Tint, Stretch Stretch, double Blur, double Veil)
{
    /// <summary>The blend of <paramref name="background"/> over the look's colours from <see cref="LookAppearance.Build"/>.</summary>
    public static LookPictureBlend Of(LookBackground background, ResourceDictionary dictionary)
    {
        ArgumentNullException.ThrowIfNull(background);
        var floor = PictureFloor.Of(background, background.Tint, dictionary);
        return new LookPictureBlend(
            LookAppearance.ToLook(dictionary, "Background"),
            LookAppearance.ToLook(dictionary, "Accent"),
            background.Tint,
            background.Fit == BackgroundFit.Fit ? Stretch.Uniform : Stretch.UniformToFill,
            background.Blur,
            Math.Max(background.Dim, floor) / 100d);
    }

    /// <exception cref="InvalidDataException">The bytes are not a picture (the look's copy was damaged after import).</exception>
    public LookPictureLayer Render(byte[] picture, int? width = null) =>
        new(LookPictureRenderer.Render(picture, Background, Accent, Tint, width), Stretch, Blur, Veil);
}
