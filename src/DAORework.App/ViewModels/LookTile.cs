using DAORework.App.Themes;
using DAORework.Core.Looks;

namespace DAORework.App.ViewModels;

/// <summary>
/// A look on Settings › <i>Look</i> (MOCK-PASSES M7): one of the four, shown by its own backdrop, or one of the player's
/// own (<see cref="Own"/>), shown by its own <see cref="Picture"/> as the window blends it, or by the backdrop of the look
/// it starts from while it has none.
/// </summary>
public sealed record LookTile(string Id, string Name, string Says, AppTheme Base, Look? Own, LookTilePicture? Picture = null)
{
    public bool HasPicture => Picture is not null;

    public static LookTile Of(AppTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return new(theme.Id, theme.Name, theme.Description, theme, null);
    }

    public static LookTile Of(Look look, LookTilePicture? picture = null)
    {
        ArgumentNullException.ThrowIfNull(look);
        var from = AppThemes.Find(look.BaseTheme) ?? AppThemes.Default; // A theme this build doesn't have shows as the default.
        return new(look.Id, look.Name, $"From {from.Name}", from, look, picture);
    }
}
