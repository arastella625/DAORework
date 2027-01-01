using DAORework.Application.Saves;
using DAORework.Cli.Composition;
using DAORework.Cli.Rendering;
using DAORework.Core.Common;
using DAORework.Core.Mods.Apply;
using Spectre.Console.Cli;

namespace DAORework.Cli.Commands.Saves;

/// <summary>Settles a put-back that stopped part way (ADR-0068 §5), as mods recover does for mods.</summary>
public sealed class SavesRecoverCommand : AsyncCommand<SavesRecoverSettings>
{
    private readonly RecoverSavesPutBack _recover;
    private readonly KeepSavesAsTheyAre _keep;
    private readonly ListSavesPutBacks _list;
    private readonly SaveBackupRenderer _renderer;
    private readonly ErrorRenderer _errors;

    public SavesRecoverCommand(RecoverSavesPutBack recover, KeepSavesAsTheyAre keep, ListSavesPutBacks list, SaveBackupRenderer renderer, ErrorRenderer errors)
    {
        _recover = recover;
        _keep = keep;
        _list = list;
        _renderer = renderer;
        _errors = errors;
    }

    public override async Task<int> ExecuteAsync(CommandContext context, SavesRecoverSettings settings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (settings.Keep)
        {
            var kept = await _keep.ExecuteAsync(new KeepSavesAsTheyAreRequest(settings.Profile), cancellationToken);
            return kept.Error is { } wrong ? await FailAsync(settings, wrong, cancellationToken) : Done("Done: your saves stay as they are now. Any backup can be put back, the one taken first too: saves list");
        }

        var choice = settings.Finish ? RecoveryChoice.Finish : RecoveryChoice.RollBack;
        if (!(await _recover.ExecuteAsync(new RecoverSavesPutBackRequest(settings.Profile, choice), cancellationToken)).TryGetValue(out var done, out var error))
        {
            return await FailAsync(settings, error, cancellationToken);
        }

        _renderer.Say(choice == RecoveryChoice.Finish ? "Done: the saves are all back in your game." : "Done: your saves are as they were before.");
        _renderer.RenderKept(done);
        return ExitCodes.Success;
    }

    private int Done(string message)
    {
        _renderer.Say(message);
        return ExitCodes.Success;
    }

    // Stopping again leaves it to settle, so what can be run next is said again.
    private async Task<int> FailAsync(SavesRecoverSettings settings, Error error, CancellationToken cancellationToken)
    {
        _errors.Render(error);
        if ((await _list.ExecuteAsync(new ListSaveBackupsRequest(settings.Profile), cancellationToken)).TryGetValue(out var putBacks, out _))
        {
            _renderer.RenderUnfinished(putBacks);
        }

        return ExitCodes.Failure;
    }
}
