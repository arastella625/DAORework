using DAORework.Application.Saves;

namespace DAORework.App.ViewModels;

/// <summary>What the top card on Saves says (M5), from how the saves stand. Pure, so each sentence can be tested.</summary>
public static class SavesWords
{
    private const int NamedAtMost = 3;

    /// <summary>What a backup left out of the saves, by name, or null when it's nothing.</summary>
    /// <param name="programs">Each by its place among the saves.</param>
    public static string? LeftOut(IReadOnlyList<string> programs)
    {
        ArgumentNullException.ThrowIfNull(programs);
        if (programs.Count == 0)
        {
            return null;
        }

        var named = programs.Take(NamedAtMost).Select(path => path[(path.LastIndexOfAny(['/', '\\']) + 1)..]).ToList();
        var more = programs.Count - named.Count;
        if (more > 0)
        {
            named.Add($"{more} more");
        }

        return named.Count == 1
            ? $"Left out {named[0]}: it's a program or a shortcut, not a save."
            : $"Left out {string.Join(", ", named.SkipLast(1))} and {named[^1]}: they're programs or shortcuts, not saves.";
    }

    /// <param name="backingUp">Whether a backup is being made.</param>
    /// <param name="count">The saves counted against the newest backup, or null before they are read.</param>
    /// <returns>The headline, or null when the card isn't shown.</returns>
    public static string? Headline(bool backingUp, SavesNotBackedUp? count) => (backingUp, count) switch
    {
        (true, _) => "Backing up your saves",
        (_, { HasBackups: false } or null) => null,
        (_, { NotBackedUp: 0 }) => "Your saves are backed up",
        (_, { NotBackedUp: 1 }) => "1 save isn't backed up",
        (_, { NotBackedUp: var n }) => $"{n} saves aren't backed up",
    };

    /// <param name="backingUp">Whether a backup is being made.</param>
    /// <param name="count">The saves counted against the newest backup, or null before they are read.</param>
    /// <param name="justNow">Whether the newest backup was made on the page just now.</param>
    /// <returns>The line under the headline, or null when the card isn't shown.</returns>
    public static string? Words(bool backingUp, SavesNotBackedUp? count, bool justNow) => (backingUp, count, justNow) switch
    {
        (true, _, _) => "This takes a moment.",
        (_, { HasBackups: false } or null, _) => null,
        (_, { Saves: 0 }, _) => "There are no saves in your game's folder now. Your backups still have them.",
        (_, { NotBackedUp: > 0 }, _) => "You've played since your newest backup.",
        (_, { Saves: 1 }, true) => "Your one save, just now.",
        (_, { NewestIsBeforePutBack: true, Saves: 1 }, _) => "Your one save is in your backups.",
        (_, { NewestIsBeforePutBack: true, Saves: var n }, _) => $"All {n} of them are in your backups.", // The ones put back are in an older one.
        (_, { Saves: 1 }, false) => "Your one save is in your newest backup.",
        (_, { Saves: var n }, true) => $"All {n} of them, just now.",
        (_, { Saves: var n }, false) => $"All {n} of them are in your newest backup.",
    };
}
