using Avalonia.Controls;

namespace DAORework.App.Themes;

/// <summary>
/// The shown look's colours, for a header of the player's own to be read against and tinted with (ADR-0065 §4 and §6).
/// <see cref="ThemeSwitcher"/> puts it in the resources under <see cref="Key"/>, or null for <i>Korcari</i>, which keeps
/// its header plain.
/// </summary>
/// <param name="Colors">The look's own dictionary, or a custom look's.</param>
public sealed record HeaderLook(ResourceDictionary Colors)
{
    /// <summary>The resource key of the shown look's.</summary>
    public const string Key = nameof(HeaderLook);

    public static HeaderLook? For(AppTheme theme, ResourceDictionary colors) => theme == AppThemes.Korcari ? null : new HeaderLook(colors);
}
