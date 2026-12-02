using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Planning;

namespace DAORework.Application.Mods.Changes;

/// <summary>Turns <c>mods activate --option</c> into the picks a plan takes (ADR-0053, P2.6-86). Reads only.</summary>
public sealed class ReadOptionPicks
{
    private readonly IModLibrary _library;

    public ReadOptionPicks(IModLibrary library)
    {
        _library = library;
    }

    /// <param name="modIds">The mods the command names.</param>
    /// <param name="arguments">Each <c>--option</c>, as typed.</param>
    /// <param name="cancellationToken">Stops reading the Library.</param>
    public async Task<Result<IReadOnlyList<ModPick>>> ExecuteAsync(IReadOnlyList<string> modIds, IReadOnlyList<string> arguments, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(modIds);
        ArgumentNullException.ThrowIfNull(arguments);
        if (arguments.Count == 0)
        {
            return Result.Success<IReadOnlyList<ModPick>>([]);
        }

        var named = modIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var mods = (await _library.ListAsync(cancellationToken)).Select(e => e.Mod).Where(m => named.Contains(m.Id)).ToList();
        var missing = named.Where(id => !mods.Any(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase))).ToList();
        return missing.Count > 0
            ? Result.Failure<IReadOnlyList<ModPick>>(new Error(
                DiagnosticCodes.ModNotInLibrary, $"Not in the library: {string.Join(", ", missing)}.", "Run mods library for the ids, or mods import to add a mod."))
            : OptionArguments.Read(mods, arguments);
    }
}
