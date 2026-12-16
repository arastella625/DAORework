using Avalonia.Data.Converters;
using DAORework.Core.Mods;

namespace DAORework.App.Views;

/// <summary>
/// Home's headline marks (ADR-0052 §5, as the owner settled them in the mock's M2): each headline's mark, drawn at
/// <see cref="Size"/>, and the theme token that tints it. Light means good: the marks that let you play glow, and red
/// stays for danger. <i>Checking your game</i> has no mark: it shows History's hourglass. <i>Welcome</i> is 96 like the
/// rest until the first run gets its full-width card, which draws it at 128 (ADR-0066 §2, P2.11-13).
/// </summary>
public static class HeadlineMarks
{
    /// <summary>The size the marks are drawn at, in device-independent pixels.</summary>
    public const int Size = 96;

    /// <summary>The doors that open as the game starts, in its moment over the window and on the card after it.</summary>
    public const string Doors = "mark-shield-play-doors-flung-open";

    /// <summary>The size the doors that fill the window were drawn at.</summary>
    public const int DoorsSize = 128;

    /// <summary>The size the small doors on <i>Last change</i> were drawn at.</summary>
    public const int SmallDoorSize = 64;

    private const string Barred = "mark-shield-applied-barred-door";
    private const string Shut = "mark-shield-applying-doors-shut";

    public static IReadOnlyDictionary<HomeHeadlineKind, (string Mark, string Tint)> All { get; } =
        new Dictionary<HomeHeadlineKind, (string Mark, string Tint)>
        {
            [HomeHeadlineKind.Welcome] = ("mark-shield-welcome-open-door", "Heading"),
            [HomeHeadlineKind.OneThingFirst] = ("mark-shield-one-thing-first-signpost", "AccentText"),
            [HomeHeadlineKind.ChangeStopped] = ("mark-shield-needs-a-look-nail", "Warning"),
            [HomeHeadlineKind.NotReady] = ("mark-shield-needs-a-look-nail", "Warning"),
            [HomeHeadlineKind.Ready] = ("mark-shield-ready-lantern", "Success"),
            [HomeHeadlineKind.ReadyWithoutMods] = ("mark-shield-without-your-mods-candle", "TextSecondary"),
            [HomeHeadlineKind.MakingChanges] = (Shut, "Heading"),
            [HomeHeadlineKind.Done] = (Barred, "Success"),
            [HomeHeadlineKind.Starting] = (Doors, "Heading"),
        };

    /// <summary>Gets every small door there is: barred while a change stands, and shut without its bar once it's undone.</summary>
    public static IReadOnlyList<string> SmallDoors { get; } = [Barred, Shut];

    public static FuncValueConverter<bool, string?> SmallDoor { get; } = new(isUndone => isUndone ? Shut : Barred);

    public static FuncValueConverter<HomeHeadlineKind, string?> Mark { get; } =
        new(kind => All.TryGetValue(kind, out var mark) ? mark.Mark : null);

    public static FuncValueConverter<HomeHeadlineKind, string?> Tint { get; } =
        new(kind => All.TryGetValue(kind, out var mark) ? mark.Tint : null);
}
