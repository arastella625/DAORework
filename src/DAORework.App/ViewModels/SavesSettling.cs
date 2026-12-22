using DAORework.Application.Saves;
using DAORework.Core.Common;
using DAORework.Core.Mods.Apply;
using DAORework.Core.Saves;

namespace DAORework.App.ViewModels;

/// <summary>The ways out of a put-back that stopped (ADR-0068 §3). Grouped so the sheet stays within five dependencies.</summary>
public sealed class SavesSettling(RecoverSavesPutBack recover, KeepSavesAsTheyAre keep)
{
    public Task<Result<SavesPutBackPlan>> SettleAsync(string profile, RecoveryChoice choice, CancellationToken cancellationToken = default) =>
        recover.ExecuteAsync(new RecoverSavesPutBackRequest(profile, choice), cancellationToken);

    public Task<Result> KeepAsync(string profile, CancellationToken cancellationToken = default) =>
        keep.ExecuteAsync(new KeepSavesAsTheyAreRequest(profile), cancellationToken);
}
