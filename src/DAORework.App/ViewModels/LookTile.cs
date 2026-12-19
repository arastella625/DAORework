using DAORework.App.Themes;
using DAORework.Core.Looks;

namespace DAORework.App.ViewModels;

/// <summary>
/// A look on Settings › <i>Look</i> (MOCK-PASSES M7), shown by its own backdrop: one of the four, or one of the
/// player's own (<see cref="Own"/>), which shows the backdrop of the look it starts from.
/// </summary>
public sealed record LookTile(string Id, string Name, string Says, AppTheme Base, Look? Own)
{
    public static LookTile Of(AppTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return new(theme.Id, theme.Name, theme.Description, theme, null);
    }

    public static LookTile Of(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        var from = AppThemes.Find(look.BaseTheme) ?? AppThemes.Default; // A theme this build doesn't have shows as the default.
        return new(look.Id, look.Name, $"From {from.Name}", from, look);
    }
}
