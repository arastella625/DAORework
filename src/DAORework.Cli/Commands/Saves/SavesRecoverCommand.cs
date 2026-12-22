using DAORework.Application.Saves;
using DAORework.Cli.Composition;
using DAORework.Cli.Rendering;
using DAORework.Core.Mods.Apply;
using Spectre.Console.Cli;

namespace DAORework.Cli.Commands.Saves;

/// <summary>Settles a put-back that stopped part way (ADR-0068 §5), as mods recover does for mods.</summary>
public sealed class SavesRecoverCommand : AsyncCommand<SavesRecoverSettings>
{
    private readonly RecoverSavesPutBack _recover;
    private readonly SaveBackupRenderer _renderer;
    private readonly ErrorRenderer _errors;

    public SavesRecoverCommand(RecoverSavesPutBack recover, SaveBackupRenderer renderer, ErrorRenderer errors)
    {
        _recover = recover;
        _renderer = renderer;
        _errors = errors;
    }

    public override async Task<int> ExecuteAsync(CommandContext context, SavesRecoverSettings settings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var choice = settings.Finish ? RecoveryChoice.Finish : RecoveryChoice.RollBack;
        if (!(await _recover.ExecuteAsync(new RecoverSavesPutBackRequest(settings.Profile, choice), cancellationToken)).TryGetValue(out var done, out var error))
        {
            _errors.Render(error);
            return ExitCodes.Failure;
        }

        _renderer.Say(choice == RecoveryChoice.Finish ? "Done: the saves are all back in your game." : "Done: your saves are as they were before.");
        _renderer.RenderKept(done);
        return ExitCodes.Success;
    }
}
