using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;
using DAORework.App.Themes;

namespace DAORework.App.Views;

/// <summary>
/// Each look's own backdrop for its tile on Settings › <i>Look</i> (Art Pass 32, M7), in its own colours over its own
/// background, whatever look is showing now. <i>Korcari</i> has none, so its tile is its background alone.
/// </summary>
public static class LookScenes
{
    public static FuncValueConverter<AppTheme, HeaderScene?> Of { get; } = new(theme => theme is null ? null : HeaderScene.For(theme, Dictionary(theme)));

    public static FuncValueConverter<AppTheme, IBrush?> BackgroundOf { get; } = new(theme =>
        theme is null ? null : (IBrush?)Dictionary(theme)[ThemeTokens.BrushKey("Background")]); // ThemeResources made every token's brush.

    private static ResourceDictionary Dictionary(AppTheme theme) =>
        (ResourceDictionary)Avalonia.Application.Current!.Resources.ThemeDictionaries[theme.Variant]; // The App registered every theme.
}
