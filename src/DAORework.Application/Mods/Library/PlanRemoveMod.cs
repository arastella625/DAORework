using DAORework.Application.Abstractions;
using DAORework.Application.Mods.Changes;
using DAORework.Application.Mods.Programs;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Planning;

namespace DAORework.Application.Mods.Library;

/// <summary>Works out what removing one mod from the Library would do, with the plan that turns it off first (ADR-0039, P2.6-81). Reads only.</summary>
public sealed class PlanRemoveMod
{
    private readonly IModLibrary _library;
    private readonly CopyFolders _folders;
    private readonly PlanTurnOn _plan;
    private readonly GetGameProgramStatus _programs;
    private readonly IProblemSearchStore _searches;

    public PlanRemoveMod(IModLibrary library, CopyFolders folders, PlanTurnOn plan, GetGameProgramStatus programs, IProblemSearchStore searches)
    {
        _library = library;
        _folders = folders;
        _plan = plan;
        _programs = programs;
        _searches = searches;
    }

    public async Task<Result<RemoveModPreview>> ExecuteAsync(PlanRemoveModRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var entry = (await _library.ListAsync(cancellationToken)).FirstOrDefault(e => StringComparer.OrdinalIgnoreCase.Equals(e.Mod.Id, request.ModId));
        if (entry is null)
        {
            return Result.Failure<RemoveModPreview>(new Error(DiagnosticCodes.ModNotInLibrary, "This mod isn't in your Library any more."));
        }

        if (!(await _folders.ReadAsync(request.DocumentsDirectory, cancellationToken)).TryGetValue(out var folders, out var error))
        {
            return Result.Failure<RemoveModPreview>(error);
        }

        if (!(await OnInGameFolderAsync(request.InstallDirectory, cancellationToken)).TryGetValue(out var programs, out error))
        {
            return Result.Failure<RemoveModPreview>(error);
        }

        if (!(await InSearchAsync(request.DocumentsDirectory, cancellationToken)).TryGetValue(out var searching, out error))
        {
            return Result.Failure<RemoveModPreview>(error);
        }

        var plan = RemoveOneMod.Plan(entry, request.DocumentsDirectory, folders, programs, searching);
        if (plan.TurnedOffOrder is null || plan.Problems.Count > 0 || request.DocumentsDirectory is not { } documents)
        {
            return Result.Success(new RemoveModPreview(plan, null));
        }

        var change = new ModChange(ModChangeKind.Set, plan.TurnedOffOrder);
        return (await _plan.ExecuteAsync(new PlanModChangeRequest(documents, change, request.InstallDirectory), cancellationToken)).TryGetValue(out var turnOff, out error)
            ? Result.Success(new RemoveModPreview(plan, turnOff))
            : Result.Failure<RemoveModPreview>(error);
    }

    /// <summary>A record that can't be read stops it, as <see cref="CopyFolders"/> does: nothing is removed on a guess.</summary>
    private async Task<Result<IReadOnlyList<string>>> OnInGameFolderAsync(string? installDirectory, CancellationToken cancellationToken) =>
        installDirectory is null ? Result.Success<IReadOnlyList<string>>([]) : await _programs.ExecuteAsync(installDirectory, cancellationToken);

    /// <summary>What the folder's search for the problem mod started with (ADR-0042): its <i>Put everything back</i> needs each of them.</summary>
    private async Task<Result<IReadOnlyList<string>>> InSearchAsync(string? documentsDirectory, CancellationToken cancellationToken)
    {
        if (documentsDirectory is null)
        {
            return Result.Success<IReadOnlyList<string>>([]);
        }

        return (await _searches.LoadAsync(documentsDirectory, cancellationToken)).TryGetValue(out var search, out var error)
            ? Result.Success(search?.Original ?? [])
            : Result.Failure<IReadOnlyList<string>>(error);
    }
}
