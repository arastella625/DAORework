using DAORework.App.Themes;
using DAORework.Core.Looks;

namespace DAORework.App.ViewModels;

/// <summary>
/// A look on Settings › <i>Look</i> (MOCK-PASSES M7), shown by its own backdrop: one of the four, or one of the
/// player's own (<see cref="Own"/>), which shows the backdrop of the look it starts from.
/// </summary>
public sealed record LookTile(string Id, string Name, string Says, AppTheme Base, Look? Own)
{
    // A few words for each of the four, as the mock has them.
    private static readonly Dictionary<AppTheme, string> _says = new()
    {
        [AppThemes.WitchOfTheWilds] = "Violet and gold",
        [AppThemes.BloodAndShadow] = "Iron, leather and bronze",
        [AppThemes.TheFade] = "Cool lavender mist",
        [AppThemes.Korcari] = "Plain, with no pictures",
    };

    public static LookTile Of(AppTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return new(theme.Id, theme.Name, _says[theme], theme, null);
    }

    public static LookTile Of(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        var from = AppThemes.Find(look.BaseTheme) ?? AppThemes.Default; // A theme this build doesn't have shows as the default.
        return new(look.Id, look.Name, $"From {from.Name}", from, look);
    }
}
