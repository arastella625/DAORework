using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;

namespace DAORework.Core.Mods.Planning;

/// <summary>
/// Reads <c>mods activate --option</c> (ADR-0053, P2.6-86): <c>CHOICE=OPTION</c>, or <c>MOD_ID:CHOICE=OPTION</c> when two
/// mods being turned on have a choice of that name. Choices and options are named as the window and the plan name them,
/// or by a choice's file name and an option's folder. Pure.
/// </summary>
public static class OptionArguments
{
    private static readonly StringComparer _names = StringComparer.OrdinalIgnoreCase;

    /// <param name="mods">The mods the command names.</param>
    /// <param name="arguments">Each <c>--option</c>, as typed.</param>
    public static Result<IReadOnlyList<ModPick>> Read(IReadOnlyList<LibraryMod> mods, IReadOnlyList<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(arguments);
        var picks = new List<ModPick>();
        foreach (var argument in arguments)
        {
            if (!ReadOne(mods, argument).TryGetValue(out var pick, out var error))
            {
                return Result.Failure<IReadOnlyList<ModPick>>(error);
            }

            if (picks.Any(p => _names.Equals(p.ModId, pick.ModId) && _names.Equals(p.Choice, pick.Choice)))
            {
                return Result.Failure<IReadOnlyList<ModPick>>(new Error(
                    DiagnosticCodes.ModOptionTwice, $"--option {argument} picks for a choice already picked.", "Give one --option for each choice."));
            }

            picks.Add(pick);
        }

        return Result.Success<IReadOnlyList<ModPick>>(picks);
    }

    private static Result<ModPick> ReadOne(IReadOnlyList<LibraryMod> mods, string argument)
    {
        var equals = argument.IndexOf('=', StringComparison.Ordinal);
        if (equals <= 0)
        {
            return Unknown(argument, "Write it as CHOICE=OPTION, or MOD_ID:CHOICE=OPTION.");
        }

        var left = argument[..equals].Trim();
        var colon = left.IndexOf(':', StringComparison.Ordinal);
        var modId = colon > 0 ? left[..colon].Trim() : null;
        var name = colon > 0 ? left[(colon + 1)..].Trim() : left;
        var matches = mods
            .Where(m => modId is null || _names.Equals(m.Id, modId))
            .SelectMany(m => ModOptions.Find(m).Where(c => _names.Equals(c.Name, name) || _names.Equals(c.Key, name)).Select(c => (Mod: m, Choice: c)))
            .ToList();
        if (matches.Count != 1)
        {
            return Unknown(argument, matches.Count == 0
                ? "None of the mods named has a choice of that name. Its preview names each choice."
                : "More than one of the mods named has a choice of that name: put the mod's id first, as MOD_ID:CHOICE=OPTION.");
        }

        var (mod, choice) = matches[0];
        var option = argument[(equals + 1)..].Trim();
        var picked = choice.Options.FirstOrDefault(o => _names.Equals(o.Name, option) || _names.Equals(o.Folder, option));
        return picked is null
            ? Unknown(argument, $"The options for {choice.Name} are: {string.Join(", ", choice.Options.Select(o => o.Name))}.")
            : Result.Success(new ModPick(mod.Id, choice.Key, picked.Folder));
    }

    private static Result<ModPick> Unknown(string argument, string recommendation) =>
        Result.Failure<ModPick>(new Error(DiagnosticCodes.ModOptionUnknown, $"--option {argument} doesn't name an option.", recommendation));
}
