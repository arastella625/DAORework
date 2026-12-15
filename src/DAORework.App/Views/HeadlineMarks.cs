using Avalonia.Data.Converters;
using DAORework.Core.Mods;

namespace DAORework.App.Views;

/// <summary>
/// Home's headline marks (ADR-0052 §5, as the owner settled them in the mock's M2): each headline's mark, drawn at
/// <see cref="Size"/>, and the theme token that tints it. Light means good: the marks that let you play glow, and red
/// stays for danger. <i>Checking your game</i> has no mark until the page emblems come (P2.11-06). <i>Welcome</i> is 96
/// like the rest until the first run gets its full-width card, which draws it at 128 (ADR-0066 §2, P2.11-13), and a
/// stopped change shares the signpost until Home gives it its own headline and the nail (P2.11-07 to P2.11-12).
/// </summary>
public static class HeadlineMarks
{
    /// <summary>The size the marks are drawn at, in device-independent pixels.</summary>
    public const int Size = 96;

    public static IReadOnlyDictionary<HomeHeadlineKind, (string Mark, string Tint)> All { get; } =
        new Dictionary<HomeHeadlineKind, (string Mark, string Tint)>
        {
            [HomeHeadlineKind.Welcome] = ("mark-shield-welcome-open-door", "Heading"),
            [HomeHeadlineKind.OneThingFirst] = ("mark-shield-one-thing-first-signpost", "AccentText"),
            [HomeHeadlineKind.NotReady] = ("mark-shield-needs-a-look-nail", "Warning"),
            [HomeHeadlineKind.Ready] = ("mark-shield-ready-lantern", "Success"),
            [HomeHeadlineKind.ReadyWithoutMods] = ("mark-shield-without-your-mods-candle", "TextSecondary"),
        };

    public static FuncValueConverter<HomeHeadlineKind, string?> Mark { get; } =
        new(kind => All.TryGetValue(kind, out var mark) ? mark.Mark : null);

    public static FuncValueConverter<HomeHeadlineKind, string?> Tint { get; } =
        new(kind => All.TryGetValue(kind, out var mark) ? mark.Tint : null);
}
