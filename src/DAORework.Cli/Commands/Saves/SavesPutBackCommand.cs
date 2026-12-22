using DAORework.Application.Saves;
using DAORework.Cli.Composition;
using DAORework.Cli.Rendering;
using DAORework.Core.Common;
using Spectre.Console.Cli;

namespace DAORework.Cli.Commands.Saves;

/// <summary>
/// Puts a backup's saves back (ADR-0068 §5): what it does is always shown first, and nothing changes without
/// confirmation (or --yes). The saves there now are backed up before the first one is written.
/// </summary>
public sealed class SavesPutBackCommand : AsyncCommand<PutBackSettings>
{
    private readonly PlanSavesPutBack _plan;
    private readonly PutSavesBack _putBack;
    private readonly ListSavesPutBacks _list;
    private readonly SaveBackupRenderer _renderer;
    private readonly ErrorRenderer _errors;

    public SavesPutBackCommand(PlanSavesPutBack plan, PutSavesBack putBack, ListSavesPutBacks list, SaveBackupRenderer renderer, ErrorRenderer errors)
    {
        _plan = plan;
        _putBack = putBack;
        _list = list;
        _renderer = renderer;
        _errors = errors;
    }

    public override async Task<int> ExecuteAsync(CommandContext context, PutBackSettings settings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!(await _plan.ExecuteAsync(new PlanSavesPutBackRequest(settings.Profile, settings.BackupFile), cancellationToken)).TryGetValue(out var plan, out var error))
        {
            return await FailAsync(settings, error, cancellationToken);
        }

        _renderer.RenderPutBack(plan);
        if (settings.DryRun)
        {
            _renderer.Say("Dry run: nothing was changed.");
            return ExitCodes.Success;
        }

        if (plan.IsEmpty)
        {
            return ExitCodes.Success;
        }

        if (!_renderer.Confirm(settings.Yes, "Put these saves back?"))
        {
            return ExitCodes.Failure;
        }

        if (!(await _putBack.ExecuteAsync(new PutSavesBackRequest(settings.Profile, plan), cancellationToken)).TryGetValue(out _, out error))
        {
            return await FailAsync(settings, error, cancellationToken);
        }

        _renderer.Say("Done: these saves are back in your game. The ones you had before are in a backup of their own, marked in: saves list");
        return ExitCodes.Success;
    }

    private async Task<int> FailAsync(PutBackSettings settings, Error error, CancellationToken cancellationToken)
    {
        _errors.Render(error);
        if ((await _list.ExecuteAsync(new ListSaveBackupsRequest(settings.Profile), cancellationToken)).TryGetValue(out var done, out _) && done.IsUnfinished)
        {
            _renderer.RenderUnfinished();
        }

        return ExitCodes.Failure;
    }
}
