using Avalonia.Controls;

namespace DAORework.App.Themes;

/// <summary>
/// The backdrop a look shows behind the header (ADR-0058): three mask tiles in the look's own colours, and how strongly
/// they may be drawn with the header's words still readable over them. <see cref="ThemeSwitcher"/> puts the shown look's
/// in the resources under <see cref="Key"/>; a look with none (<i>Korcari</i>, or one with a picture) has null there.
/// </summary>
public sealed class HeaderScene
{
    /// <summary>The resource key of the shown look's scene.</summary>
    public const string Key = nameof(HeaderScene);

    /// <summary>The band's height, which is the tiles', in device-independent pixels.</summary>
    public const int BandHeight = 64;

    /// <summary>The tiles' width before they repeat.</summary>
    public const int TileWidth = 1024;

    // Far, then the air, then near: the order they are drawn in (ADR-0058 §2), each with the token that colours it.
    private static readonly Dictionary<AppTheme, (string Name, (string Token, double Strength) Far, (string Token, double Strength) Air, (string Token, double Strength) Near)> _scenes = new()
    {
        [AppThemes.WitchOfTheWilds] = ("witch", ("AccentSecondary", 0.18), ("TextSecondary", 0.22), ("Background", 0.7)),
        [AppThemes.BloodAndShadow] = ("blood", ("AccentText", 0.6), ("AccentText", 0.9), ("Background", 0.8)),
        [AppThemes.TheFade] = ("fade", ("Border", 0.6), ("AccentText", 0.6), ("Background", 0.8)),
    };

    private readonly Lazy<(double Words, double Error)> _strength;

    private HeaderScene(IReadOnlyList<HeaderLayer> layers, ResourceDictionary colors)
    {
        Layers = layers;
        _strength = new Lazy<(double, double)>(() => HeaderReadability.Measure(layers, colors));
    }

    /// <summary>Gets the layers, bottom to top.</summary>
    public IReadOnlyList<HeaderLayer> Layers { get; }

    /// <summary>Gets how much of their strength the layers keep, 0 to 1, with the header's words readable (ADR-0058 §5).</summary>
    public double Strength => _strength.Value.Words;

    /// <summary>Gets the same while a status line shows an error, whose red needs a quieter band.</summary>
    public double StrengthUnderError => _strength.Value.Error;

    /// <returns>The scene of <paramref name="theme"/> in <paramref name="colors"/> (its own, or a custom look's), or null when it has none.</returns>
    public static HeaderScene? For(AppTheme theme, ResourceDictionary colors)
    {
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(colors);
        if (!_scenes.TryGetValue(theme, out var scene))
        {
            return null;
        }

        HeaderLayer Layer(string layer, (string Token, double Strength) drawn, Avalonia.Vector drift, HeaderFade fade) =>
            new($"backdrop-{scene.Name}-{layer}", ThemeResources.ColorOf(colors, drawn.Token), drawn.Strength, drift, fade);

        var embers = theme == AppThemes.BloodAndShadow;
        return new HeaderScene(
            [
                Layer("far", scene.Far, new(-2, 0), HeaderFade.Top),
                Layer("air", scene.Air, embers ? new(1.5, -6) : new(-6, 0), embers ? HeaderFade.TopAndBottom : HeaderFade.Top),
                Layer("near", scene.Near, new(-4, 0), HeaderFade.None),
            ],
            colors);
    }
}
