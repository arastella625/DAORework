using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>What putting a backup's saves back, or undoing that, would do: the preview (ADR-0068 §2). Changes nothing.</summary>
public sealed class PlanSavesPutBack(FindSavesFolder find, ReadSavesPutBack read)
{
    public async Task<Result<SavesPutBackPlan>> ExecuteAsync(PlanSavesPutBackRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!(await find.ExecuteAsync(request.ProfileName, cancellationToken)).TryGetValue(out var folder, out var error))
        {
            return Result.Failure<SavesPutBackPlan>(error);
        }

        if (folder.Unfinished is { } unfinished)
        {
            return Result.Failure<SavesPutBackPlan>(PutBackErrors.StoppedBy(unfinished));
        }

        if (!(await read.ExecuteAsync(folder, new PutBackSources(request.BackupFile, request.IsUndo), cancellationToken)).TryGetValue(out var work, out error))
        {
            return Result.Failure<SavesPutBackPlan>(error);
        }

        using (work)
        {
            return Result.Success(work.Plan);
        }
    }
}
