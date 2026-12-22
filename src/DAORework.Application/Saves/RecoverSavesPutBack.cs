using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>
/// Settles a put-back that stopped part way (ADR-0068 §3): finishes it, or puts back the saves there were before it. A
/// save made since it stopped is in no backup, so it stays, and <see cref="SavesPutBackPlan.SavedSince"/> names it.
/// </summary>
public sealed class RecoverSavesPutBack(FindSavesFolder find, ReadSavesPutBack read, SavesPutBackRunner runner)
{
    public async Task<Result<SavesPutBackPlan>> ExecuteAsync(RecoverSavesPutBackRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!(await find.ExecuteAsync(request.ProfileName, cancellationToken)).TryGetValue(out var folder, out var error))
        {
            return Result.Failure<SavesPutBackPlan>(error);
        }

        if (folder.Unfinished is not { } journal)
        {
            return Result.Failure<SavesPutBackPlan>(PutBackErrors.NothingUnfinished);
        }

        if (!(await read.ExecuteAsync(folder, PutBackSources.Settling(journal, request.Choice), cancellationToken)).TryGetValue(out var work, out error))
        {
            return Result.Failure<SavesPutBackPlan>(error);
        }

        using (work)
        {
            var settled = await runner.SettleAsync(work, cancellationToken);
            return settled.Error is { } wrong ? Result.Failure<SavesPutBackPlan>(wrong) : Result.Success(work.Plan);
        }
    }
}
