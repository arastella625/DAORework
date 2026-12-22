using DAORework.Application.Saves;
using DAORework.Cli.Commands.Profiles;
using DAORework.Cli.Composition;
using DAORework.Cli.Rendering;
using Spectre.Console.Cli;

namespace DAORework.Cli.Commands.Saves;

public sealed class SavesListCommand : AsyncCommand<ProfileNameSettings>
{
    private readonly ListSaveBackups _listSaveBackups;
    private readonly ListSavesPutBacks _putBacks;
    private readonly SaveBackupRenderer _renderer;
    private readonly ErrorRenderer _errors;

    public SavesListCommand(ListSaveBackups listSaveBackups, ListSavesPutBacks putBacks, SaveBackupRenderer renderer, ErrorRenderer errors)
    {
        _listSaveBackups = listSaveBackups;
        _putBacks = putBacks;
        _renderer = renderer;
        _errors = errors;
    }

    public override async Task<int> ExecuteAsync(CommandContext context, ProfileNameSettings settings, CancellationToken cancellationToken)
    {
        var request = new ListSaveBackupsRequest(settings.Profile);
        if (!(await _listSaveBackups.ExecuteAsync(request, cancellationToken)).TryGetValue(out var backups, out var error))
        {
            _errors.Render(error);
            return ExitCodes.Failure;
        }

        _renderer.RenderList(settings.Profile, backups);
        if ((await _putBacks.ExecuteAsync(request, cancellationToken)).TryGetValue(out var putBacks, out _) && putBacks.IsUnfinished)
        {
            _renderer.RenderUnfinished();
        }

        return ExitCodes.Success;
    }
}
