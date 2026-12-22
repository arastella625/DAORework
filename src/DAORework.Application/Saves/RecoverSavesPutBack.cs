using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>
/// Settles a put-back that stopped part way (ADR-0068 §3): finishes it, or puts back the saves there were before it. A
/// save made since it stopped is in no backup, so it stays, and <see cref="SavesPutBackPlan.SavedSince"/> names it.
/// </summary>
public sealed class RecoverSavesPutBack(HoldSavesFolder hold, ReadSavesPutBack read, SavesPutBackRunner runner)
{
    public async Task<Result<SavesPutBackPlan>> ExecuteAsync(RecoverSavesPutBackRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!(await hold.ExecuteAsync(request.ProfileName, cancellationToken)).TryGetValue(out var held, out var error))
        {
            return Result.Failure<SavesPutBackPlan>(error);
        }

        using (held)
        {
            return held.Folder.Unfinished switch
            {
                null => Result.Failure<SavesPutBackPlan>(PutBackErrors.NothingUnfinished),
                { CanSettle: true, Journal: { } journal } => await SettleAsync(held.Folder, PutBackSources.Settling(journal, request.Choice), cancellationToken),
                var stuck => Result.Failure<SavesPutBackPlan>(PutBackErrors.StoppedBy(stuck)),
            };
        }
    }

    private async Task<Result<SavesPutBackPlan>> SettleAsync(SavesFolder folder, PutBackSources sources, CancellationToken cancellationToken)
    {
        if (!(await read.ExecuteAsync(folder, sources, cancellationToken)).TryGetValue(out var work, out var error))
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
