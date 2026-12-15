using Avalonia.Data.Converters;
using DAORework.Core.Mods.Library;

namespace DAORework.App.Views;

/// <summary>
/// The crest of a mod with no picture of its own (ADR-0050 §3, ADR-0052): a banner sewn with its kind's sign, so it is
/// never taken for one of Home's shields, which say how the game is. Each size is its own drawing, for the place it is
/// shown in. The kind in words is under the mod's <i>Details</i>.
/// </summary>
public static class ModCrests
{
    /// <summary>The theme token every crest is tinted with.</summary>
    public const string Tint = "Heading";

    /// <summary>The size of a crest in a row of the list, in device-independent pixels.</summary>
    public const int RowSize = 40;

    /// <summary>The size of a crest on a card and on the mod's page, in device-independent pixels.</summary>
    public const int PageSize = 96;

    public static IReadOnlyDictionary<ModKind, string> All { get; } = new Dictionary<ModKind, string>
    {
        [ModKind.Override] = "mark-banner-override-hammer",
        [ModKind.AddIn] = "mark-banner-add-in-key",
        [ModKind.GameProgram] = "mark-banner-runs-in-the-game-wheel",
    };

    public static FuncValueConverter<ModKind, string?> Mark { get; } = new(kind => All.GetValueOrDefault(kind));
}
