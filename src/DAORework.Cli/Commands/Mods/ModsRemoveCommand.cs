using DAORework.Application.Mods.Apply;
using DAORework.Application.Mods.Library;
using DAORework.Application.Profiles;
using DAORework.Cli.Composition;
using DAORework.Cli.Rendering;
using DAORework.Core.Mods.Planning;
using Spectre.Console.Cli;

namespace DAORework.Cli.Commands.Mods;

/// <summary>
/// Takes mods out of the library (ADR-0039, P2.6-82), one at a time, as <i>Remove from Library</i> does in the window: the
/// preview first, a mod that is on turned off through the usual change, and only then the removal. Each mod is planned
/// after the one before has gone, so no plan is older than the press that applies it.
/// </summary>
public sealed class ModsRemoveCommand : AsyncCommand<ModChangeSettings>
{
    private readonly GetProfile _getProfile;
    private readonly ModRemovalSteps _steps;
    private readonly RemovalRenderer _removal;
    private readonly ModChangeRenderer _changes;
    private readonly ErrorRenderer _errors;

    public ModsRemoveCommand(GetProfile getProfile, ModRemovalSteps steps, RemovalRenderer removal, ModChangeRenderer changes, ErrorRenderer errors)
    {
        _getProfile = getProfile;
        _steps = steps;
        _removal = removal;
        _changes = changes;
        _errors = errors;
    }

    public override async Task<int> ExecuteAsync(CommandContext context, ModChangeSettings settings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!(await ModsDocuments.FoldersAsync(_getProfile, settings.Profile, cancellationToken)).TryGetValue(out var folders, out var error))
        {
            _errors.Render(error);
            return ExitCodes.Failure;
        }

        foreach (var modId in settings.ModIds.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var exitCode = await RemoveAsync(new PlanRemoveModRequest(modId, folders.Documents, folders.Install), settings, cancellationToken);
            if (exitCode != ExitCodes.Success)
            {
                return exitCode;
            }
        }

        return ExitCodes.Success;
    }

    private async Task<int> RemoveAsync(PlanRemoveModRequest request, ModChangeSettings settings, CancellationToken cancellationToken)
    {
        if (!(await _steps.Plan.ExecuteAsync(request, cancellationToken)).TryGetValue(out var preview, out var error))
        {
            _errors.Render(error, $"Cannot plan removing {request.ModId}");
            return ExitCodes.Failure;
        }

        if (StopBeforeRemoving(preview, settings) is { } stopped)
        {
            return stopped;
        }

        if (preview.TurnOff is { } off && await TurnOffAsync(request.DocumentsDirectory!, off, cancellationToken) is { } failed)
        {
            return failed;
        }

        if ((await _steps.Remove.ExecuteAsync([request.ModId], cancellationToken)).Error is { } removeError)
        {
            _errors.Render(removeError);
            return ExitCodes.Failure;
        }

        _removal.RenderRemoved(preview.Plan);
        return ExitCodes.Success;
    }

    /// <summary>Shows the preview, then decides as <see cref="PlanGate"/> does: never when something stops it, not on a dry run, and only once confirmed (or --yes).</summary>
    /// <returns>The exit code when it is not to be removed; null to remove it.</returns>
    private int? StopBeforeRemoving(RemoveModPreview preview, ModChangeSettings settings)
    {
        _removal.RenderPreview(preview, _steps.Remove.GoesToRecycleBin);
        if (preview.Plan.Problems.Count > 0)
        {
            return ExitCodes.Failure;
        }

        if (preview.TurnOff is { } turnOff)
        {
            _changes.RenderPlan(turnOff, settings.ListFiles);
            if (turnOff.IsBlocked)
            {
                return ExitCodes.Failure;
            }
        }

        if (settings.DryRun)
        {
            _changes.Say(settings.ModIds.Length > 1
                ? "Dry run: nothing was changed. Each mod was planned as if it were the only one: removing them plans each once the one before has gone."
                : "Dry run: nothing was changed.");
            return ExitCodes.Success;
        }

        return _changes.Confirm(settings.Yes, "Remove it?") ? null : ExitCodes.Failure;
    }

    /// <summary>Turns the mod off through the usual change. A mod that owns no file there only leaves the record.</summary>
    /// <returns>The exit code when it didn't, so nothing is removed; null when it is off.</returns>
    private async Task<int?> TurnOffAsync(string documents, ModActivationPlan turnOff, CancellationToken cancellationToken)
    {
        if ((await _steps.Swap.CheckAsync(documents, turnOff, cancellationToken)).Error is { } stale)
        {
            _errors.Render(stale, "Nothing was removed");
            return ExitCodes.Failure;
        }

        if (turnOff.IsEmpty)
        {
            await _steps.Swap.ExecuteAsync(documents, turnOff, cancellationToken);
            return null;
        }

        if (!(await _steps.Apply.ExecuteAsync(new ApplyModPlanRequest(documents, turnOff), cancellationToken)).TryGetValue(out var report, out var error))
        {
            _errors.Render(error, "The change did not complete, so nothing was removed");
            return ExitCodes.Failure;
        }

        _changes.RenderApplied(report);
        return null;
    }
}
