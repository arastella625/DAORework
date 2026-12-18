using DAORework.Core.Fixes;

namespace DAORework.App.ViewModels;

/// <summary>
/// What a fix's preview says, as M4 settled it (ADR-0066 §3): a title naming the switch that was pressed, and what the
/// change does in a player's words. The files it touches are under <i>Show details</i>.
/// </summary>
internal static class FixWords
{
    public const string Undo = "You can undo it in History.";

    public static string Title(string fix, FixChangeKind kind) => (fix, kind) switch
    {
        (FixIds.Dxvk, FixChangeKind.Apply) => "Set up DXVK",
        (FixIds.LargeAddressAware, _) => $"{Verb(kind)} the 4 GB patch",
        _ => $"{Verb(kind)} {FixIds.DisplayName(fix)}",
    };

    public static string Button(string fix, FixChangeKind kind) => (fix, kind) switch
    {
        (FixIds.Dxvk, FixChangeKind.Apply) => "Set it up",
        _ => Verb(kind),
    };

    public static IReadOnlyList<string> Lines(string fix, FixChangeKind kind) => (fix, kind) switch
    {
        (FixIds.LargeAddressAware, FixChangeKind.Apply) =>
            ["Changes a copy of the game's program, and keeps the original.", "Lets the game use up to 4 GB of memory.", Undo],
        (FixIds.Dxvk, FixChangeKind.Apply) => ["Puts DXVK beside the game's program, and keeps any file it replaces.", Undo],
        _ => ["Puts the original files back.", Undo],
    };

    private static string Verb(FixChangeKind kind) => kind == FixChangeKind.Apply ? "Turn on" : "Turn off";
}
