using Avalonia.Media;
using DAORework.App.Themes;

namespace DAORework.App.ViewModels;

/// <summary>
/// A look's picture as its tile shows it: the window's own blend (<see cref="LookPictureBlend"/>), drawn over and veiled by
/// the look's own background, as the window draws it behind the pages (owner, 2026-12-20: <i>Match the window</i>).
/// </summary>
public sealed record LookTilePicture(LookPictureLayer Layer, IBrush Ground) : IDisposable
{
    /// <summary>A tile is about a quarter as wide as the window, so its blur is a quarter as wide to look the same.</summary>
    public const double BlurScale = 0.25;

    public IImage Image => Layer.Picture;

    /// <summary>Gets the blend it was drawn by, so a change to the look can tell whether its pixels still stand.</summary>
    internal LookPictureBlend? Blend { get; init; }

    public Stretch Stretch => Layer.Stretch;

    public double Veil => Layer.Veil;

    public IEffect? Blur => Layer.Blur > 0 ? new ImmutableBlurEffect(Layer.Blur * BlurScale) : null;

    /// <summary>Frees the picture once no tile shows it, as a mod page's pictures are.</summary>
    public void Dispose() => (Layer.Picture as IDisposable)?.Dispose();
}
