using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Fixes;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Planning;
using DAORework.Core.Profiles;

namespace DAORework.Application.Diagnostics.Rules;

/// <summary>
/// Names mods that run inside the game and are on, but were placed before DAORework knew where they go (ADR-0033 §6a),
/// and says how to put each right. Report only: nothing is moved without the player.
/// </summary>
public sealed class MisplacedProgramsRule : IDiagnosticRule
{
    private readonly IDeploymentRecordStore _records;
    private readonly IModLibrary _library;

    public MisplacedProgramsRule(IDeploymentRecordStore records, IModLibrary library)
    {
        _records = records;
        _library = library;
    }

    public async Task<IReadOnlyList<DiagnosticIssue>> EvaluateAsync(RuntimeProfile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (string.IsNullOrWhiteSpace(profile.InstallDirectory))
        {
            return [];
        }

        if (!(await _records.LoadAsync(profile.InstallDirectory, cancellationToken)).TryGetValue(out var record, out _) || !MayHoldOne(record))
        {
            return []; // Of a record that can't be read, BinShipProgramsRule says why.
        }

        IReadOnlyList<LibraryEntry> library;
        try
        {
            library = await _library.ListAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return [Warning($"Couldn't check where your mods' programs are: {exception.Message}", null)];
        }

        var misplaced = library.Where(e => IsPlacedElsewhere(e.Mod, record)).Select(e => e.Mod.Name).ToList();
        if (misplaced.Count == 0)
        {
            return [];
        }

        return [
            Warning(
                $"On, but in a folder where nothing loads {(misplaced.Count == 1 ? "it" : "them")}: {string.Join(", ", misplaced)}.",
                "Turn each one off and on again. DAORework now puts it where it's loaded from.")
        ];
    }

    private static DiagnosticIssue Warning(string message, string? recommendation) =>
        new(DiagnosticSeverity.Warning, DiagnosticCodes.ModProgramMisplaced, message, recommendation);

    /// <summary>
    /// Whether a mod has a DLL loose in <c>bin_ship</c> that Windows wouldn't load by its name, as a misplaced plugin has.
    /// The check runs after every change, so the Library is read only then (ADR-0059).
    /// </summary>
    private static bool MayHoldOne(DeploymentRecord record) =>
        record.Files.Any(f => !FixIds.IsFixEntry(f.ModId)
            && f.TargetPath.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
            && f.TargetPath.LastIndexOf('/') == GamePaths.BinShipDirectoryName.Length
            && !ProxyDlls.Contains(f.TargetPath[(GamePaths.BinShipDirectoryName.Length + 1)..]));

    private static bool IsPlacedElsewhere(LibraryMod mod, DeploymentRecord record)
    {
        if (mod.Kind != ModKind.GameProgram || !record.ActiveModIds.Contains(mod.Id, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        var targets = GameProgramLayout.Targets(mod.Files).Select(t => t.TargetPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return record.Files.Any(f => f.ModId.Equals(mod.Id, StringComparison.OrdinalIgnoreCase) && !targets.Contains(f.TargetPath));
    }
}
