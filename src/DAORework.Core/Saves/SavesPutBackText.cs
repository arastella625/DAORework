using DAORework.Core.Common;

namespace DAORework.Core.Saves;

/// <summary>
/// A put-back in a player's words (ADR-0068 §2): what comes back by character, what is replaced, what goes again and
/// what stays. The window's sheet and the command line both say it. Pure.
/// </summary>
public static class SavesPutBackText
{
    private const int SlotsNamed = 6; // More than this and the sentence says how many instead.

    /// <summary>What it does, a sentence a line, or that there's nothing to do.</summary>
    public static IReadOnlyList<string> Lines(SavesPutBackPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var lines = new List<string>();
        if (plan.IsEmpty)
        {
            lines.Add(plan.IsUndo ? "Your saves are already as they were before it." : "These saves are already in your game.");
        }

        if (plan is { PutBackSince: true, IsEmpty: false })
        {
            lines.Add("You've put saves back again since then. This goes back to before that too.");
        }

        var back = plan.Writes.Select(file => SavePlace.Of(file.Path)).ToList();
        var oneCharacter = back.Select(place => place.Character).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 1;
        lines.AddRange(back.GroupBy(place => place.Character, StringComparer.OrdinalIgnoreCase).Select(ComesBack));
        lines.AddRange(plan.Writes.Where(file => file.ReplacesSha256 is not null).Select(file => SavePlace.Of(file.Path))
            .Where(place => place.Save is not null).Distinct()
            .GroupBy(place => place.Character, StringComparer.OrdinalIgnoreCase)
            .SelectMany(character => Replaced([.. character], oneCharacter, plan.IsUndo)));
        if (Counted(plan.Removals.Select(file => file.Path)) is { } gone)
        {
            lines.Add($"{gone.Said} that came back {(gone.IsOne ? "goes" : "go")} away again.");
        }

        if (Counted(plan.SavedSince.Select(file => file.Path)) is { } since)
        {
            lines.Add($"{since.Said} you've made since then {(since.IsOne ? "stays as it is" : "stay as they are")}.");
        }

        if (Stays(plan) is { } stays)
        {
            lines.Add(stays);
        }

        return lines;
    }

    /// <summary>Every file and what happens to it, for <i>Show details</i>.</summary>
    public static IReadOnlyList<string> Details(SavesPutBackPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return
        [
            .. plan.Writes.Select(file => $"{(file.ReplacesSha256 is null ? "Comes back" : "Replaced")}: {file.Path} ({new ByteSize(file.Entry.SizeBytes)})"),
            .. plan.Removals.Select(file => $"Goes away: {file.Path}"),
            .. plan.SavedSince.Select(file => $"Saved since, so it stays: {file.Path}"),
        ];
    }

    private static string ComesBack(IGrouping<string?, SavePlace> character)
    {
        var saves = character.Select(place => place.Save).OfType<string>().Distinct().Count();
        var said = saves > 0 ? Count(saves, "save") : Count(character.Count(), "file");
        var one = (saves > 0 ? saves : character.Count()) == 1;
        return $"{(character.Key is null ? "Beside your characters" : character.Key)}: {said} {(one ? "comes" : "come")} back.";
    }

    private static List<string> Replaced(IReadOnlyList<SavePlace> places, bool oneCharacter, bool isUndo)
    {
        var lines = new List<string>();
        var reused = places.Where(place => place.IsReused).Select(place => place.Save).OfType<string>().OrderDescending(StringComparer.Ordinal).ToList(); // The quick save first.
        if (reused.Count > 0)
        {
            lines.Add(GoesBack(oneCharacter ? "Your" : $"{places[0].Character}'s", reused, isUndo));
        }

        var slots = places.Where(place => !place.IsReused).Select(place => place.Save).OfType<string>().ToList();
        if (slots.Count > 0)
        {
            var where = slots.Count > SlotsNamed ? string.Empty : $" in {Listed(slots)}";
            lines.Add($"{(oneCharacter ? string.Empty : $"{places[0].Character}: ")}{Count(slots.Count, "save")}{where} {(slots.Count == 1 ? "is" : "are")} replaced.");
        }

        return lines;
    }

    // The game writes these again and again, so the backup's are older than the player may think.
    private static string GoesBack(string whose, List<string> reused, bool isUndo)
    {
        var one = reused.Count == 1;
        var to = isUndo ? (one ? "how it was" : "how they were") : "this backup's";
        return $"{whose} {string.Join(" and ", reused)} {(one ? "goes" : "go")} back to {to}.";
    }

    // Only a save is counted: the game keeps other files beside them, which stay too and need no saying.
    private static string? Stays(SavesPutBackPlan plan)
    {
        var saves = plan.Stays.Where(file => SaveGames.IsSave(file.Path)).ToList();
        if (saves.Count == 0)
        {
            return null;
        }

        var why = saves.TrueForAll(file => file.WrittenAtUtc > plan.MadeAtUtc)
            ? $"{(saves.Count == 1 ? "is" : "are")} newer than this backup"
            : $"{(saves.Count == 1 ? "isn't" : "aren't")} in this backup";
        return $"{Count(saves.Count, "save")} {why} and {(saves.Count == 1 ? "stays as it is" : "stay as they are")}.";
    }

    // In saves, or in files when all of them are beside the saves, such as a character's portrait. Null for none.
    private static (string Said, bool IsOne)? Counted(IEnumerable<string> paths)
    {
        var places = paths.Select(SavePlace.Of).ToList();
        var saves = places.Where(place => place.Save is not null).Distinct().Count();
        var count = saves > 0 ? saves : places.Count;
        return count == 0 ? null : (Count(count, saves > 0 ? "save" : "file"), count == 1);
    }

    private static string Count(int count, string one) => count == 1 ? $"1 {one}" : $"{count} {one}s";

    private static string Listed(List<string> names) =>
        names.Count == 1 ? names[0] : $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";
}
