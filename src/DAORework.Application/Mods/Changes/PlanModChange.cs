using DAORework.Application.Abstractions;
using DAORework.Application.Mods.Adoption;
using DAORework.Application.Mods.Combining;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Planning;

namespace DAORework.Application.Mods.Changes;

/// <summary>
/// Works out the plan for a requested change (ROADMAP P2-06): the new ordered list of active mods from the deployment
/// record, the target mods from the library, and the documents folder's current state; then the planner (P2-03).
/// Reads only. An unfinished apply is settled first, since its folder is in neither end state.
/// </summary>
public sealed class PlanModChange
{
    private readonly IDeploymentRecordStore _records;
    private readonly IModLibrary _library;
    private readonly IDocumentsScanner _scanner;
    private readonly IApplyJournalStore _journals;
    private readonly ReadInstallOverride _installOverride;

    public PlanModChange(IDeploymentRecordStore records, IModLibrary library, IDocumentsScanner scanner, IApplyJournalStore journals, ReadInstallOverride installOverride)
    {
        _records = records;
        _library = library;
        _scanner = scanner;
        _journals = journals;
        _installOverride = installOverride;
    }

    public async Task<Result<ModActivationPlan>> ExecuteAsync(PlanModChangeRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var documents = request.DocumentsDirectory;
        if (await _journals.LoadAsync(documents, cancellationToken) is not null)
        {
            return Failure(DiagnosticCodes.ModApplyUnfinished, $"An earlier mod change in {documents} did not finish.", "Finish it or undo it in History first, or run mods recover.");
        }

        if (!(await _records.LoadAsync(documents, cancellationToken)).TryGetValue(out var record, out var error))
        {
            return Result.Failure<ModActivationPlan>(error);
        }

        var mods = await TargetModsAsync(record, request.Change, cancellationToken);
        if (!mods.TryGetValue(out var all, out error))
        {
            return Result.Failure<ModActivationPlan>(error);
        }

        // A mod with options goes in with its picked copies only (ADR-0053).
        var picked = ModPicks.Apply(record, all, request.Picks, request.Change.Kind == ModChangeKind.Activate, request.Choosing);
        var targets = picked.Mods;

        // Copies of chargenmorphcfg.xml from several mods are combined into one file (ADR-0025).
        if (!(await CombineChargenMorph.PrepareAsync(_library, targets, cancellationToken)).TryGetValue(out var combine, out error))
        {
            return Result.Failure<ModActivationPlan>(error);
        }

        var paths = record.Files.Select(f => f.TargetPath)
            .Concat(targets.SelectMany(m => ModLayout.Map(m).TryGetValue(out var files, out _) ? files.Select(f => f.TargetPath) : []))
            .Concat(combine.TargetPaths)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (!(await RecordedCopies.ScanAsync(_scanner, documents, record, paths, cancellationToken)).TryGetValue(out var disk, out error))
        {
            return Result.Failure<ModActivationPlan>(error);
        }

        var hashes = await UnmanagedCopies.WithHashesAsync(_scanner, documents, record, targets, combine.Combined, disk, cancellationToken);
        var installOverride = _installOverride.Execute(request.InstallDirectory);
        return ModActivationPlanner.Plan(new PlanInput(record, targets, disk.UnmanagedOverridePaths, hashes, disk.RegisteredAddInUids)
        {
            Combined = combine.Combined,
            CombineProblems = combine.Problems,
            InstallOverridePaths = installOverride.IsSuccess ? installOverride.Value.Paths : [],
            InstallOverrideProblem = installOverride.Error?.Message,
            RestoredAddIns = request.RestoredAddIns,
            Picks = picked.Picks,
            Choices = picked.Choices,
        });
    }

    private static Result<ModActivationPlan> Failure(string code, string message, string? recommendation = null) =>
        Result.Failure<ModActivationPlan>(new Error(code, message, recommendation));

    private async Task<Result<IReadOnlyList<LibraryMod>>> TargetModsAsync(DeploymentRecord record, ModChange change, CancellationToken cancellationToken)
    {
        var library = (await _library.ListAsync(cancellationToken)).ToDictionary(e => e.Mod.Id, e => e.Mod, StringComparer.OrdinalIgnoreCase);
        if (change.Kind == ModChangeKind.Deactivate && change.ModIds.FirstOrDefault(id => !record.ActiveModIds.Contains(id, StringComparer.OrdinalIgnoreCase)) is { } inactive)
        {
            return Result.Failure<IReadOnlyList<LibraryMod>>(new Error(DiagnosticCodes.ModNotActive, $"{inactive} is not active in this documents folder."));
        }

        var targetIds = change.Apply(record.ActiveModIds);
        var missing = targetIds.Where(id => !library.ContainsKey(id)).ToList();
        return missing.Count > 0
            ? Result.Failure<IReadOnlyList<LibraryMod>>(new Error(
                DiagnosticCodes.ModNotInLibrary,
                $"Not in the library: {string.Join(", ", missing)}.",
                "Run mods library for the ids, or mods import to add a mod."))
            : Result.Success<IReadOnlyList<LibraryMod>>(targetIds.Select(id => library[id]).ToList());
    }
}
