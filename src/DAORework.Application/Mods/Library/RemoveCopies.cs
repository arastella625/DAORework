using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;

namespace DAORework.Application.Mods.Library;

/// <summary>
/// Removes copies from the library for good (ADR-0039). What is on is checked again here, since the preview may be old:
/// a copy on anywhere, or a change that didn't finish, stops it before anything goes.
/// </summary>
public sealed class RemoveCopies
{
    private readonly IModRemover _remover;
    private readonly CopyFolders _folders;

    public RemoveCopies(IModRemover remover, CopyFolders folders)
    {
        _remover = remover;
        _folders = folders;
    }

    /// <summary>Gets a value indicating whether what is removed can still be put back from the Recycle Bin.</summary>
    public bool GoesToRecycleBin => _remover.GoesToRecycleBin;

    public async Task<Result> ExecuteAsync(IReadOnlyList<string> modIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(modIds);
        if (!(await _folders.ReadAsync(null, cancellationToken)).TryGetValue(out var folders, out var error))
        {
            return Result.Failure(error);
        }

        if (folders.FirstOrDefault(f => f.Unfinished) is { } unfinished)
        {
            return Result.Failure(new Error(DiagnosticCodes.ModApplyUnfinished, $"A change in {unfinished.DocumentsDirectory} didn't finish.", "Finish it or undo it in History first."));
        }

        if (folders.FirstOrDefault(f => f.ActiveModIds.Intersect(modIds, StringComparer.OrdinalIgnoreCase).Any()) is { } on)
        {
            return Result.Failure(new Error(DiagnosticCodes.ModCopyStillOn, $"What's being removed is still on in {on.DocumentsDirectory}, so nothing was removed.", "Turn it off there first."));
        }

        var failed = modIds.Select(id => (Id: id, Error: Remove(id, cancellationToken))).Where(r => r.Error is not null).ToList();
        if (failed.Count > 0)
        {
            var removed = modIds.Count - failed.Count;
            var first = failed[0].Error!; // The filter above keeps only failures.
            return Result.Failure(removed == 0 ? first : first with { Message = $"Removed {removed} of {modIds.Count}. {first.Message}" });
        }

        return Result.Success();
    }

    private Error? Remove(string modId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return _remover.Remove(modId).Error;
    }
}
