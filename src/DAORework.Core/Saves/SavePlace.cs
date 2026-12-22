using System.Globalization;
using DAORework.Core.Common;

namespace DAORework.Core.Saves;

/// <summary>
/// Which character's save a file under <c>Characters</c> is part of, and how a player names that save:
/// <c>Lyra/Saves/Slot_4/Slot_4.das</c> is Lyra's <i>Slot 4</i>. <see cref="Save"/> is null for a file beside the saves.
/// </summary>
public sealed record SavePlace(string? Character, string? Save)
{
    public const string QuickSave = "quick save";
    public const string AutoSave = "autosave";

    /// <summary>Gets a value indicating whether the game writes this save again by itself, rather than the player choosing its slot.</summary>
    public bool IsReused => Save == QuickSave || Save == AutoSave;

    /// <summary>Gets what a player calls it: <i>Lyra's Slot 4</i>.</summary>
    public string Said => (Character, Save) switch
    {
        (null, _) => "A file beside your characters",
        (_, null) => $"A file of {Character}'s",
        _ => $"{Character}'s {Save}",
    };

    public static SavePlace Of(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var parts = path.Split('/');
        return parts switch
        {
            [var character, var saves, var save, _, ..] when saves.Equals(GamePaths.SavesDirectoryName, StringComparison.OrdinalIgnoreCase) => new(character, Named(save)),
            [var character, _, ..] => new(character, null),
            _ => new(null, null),
        };
    }

    private static string Named(string folder) => folder switch
    {
        _ when folder.Equals(GamePaths.QuickSaveDirectoryName, StringComparison.OrdinalIgnoreCase) => QuickSave,
        _ when folder.Equals(GamePaths.AutoSaveDirectoryName, StringComparison.OrdinalIgnoreCase) => AutoSave,
        _ when folder.StartsWith(GamePaths.SlotDirectoryPrefix, StringComparison.OrdinalIgnoreCase)
            && int.TryParse(folder[GamePaths.SlotDirectoryPrefix.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var slot) => $"Slot {slot}",
        _ => folder,
    };
}
