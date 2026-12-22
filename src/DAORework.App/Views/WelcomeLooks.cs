using DAORework.App.Themes;
using DAORework.App.ViewModels;

namespace DAORework.App.Views;

/// <summary>The four looks <i>Welcome</i> offers (ADR-0066 §7, ADR-0072 §1); a player's own come later, from Settings.</summary>
public static class WelcomeLooks
{
    public static IReadOnlyList<LookTile> Four { get; } = [.. AppThemes.All.Select(LookTile.Of)];
}
