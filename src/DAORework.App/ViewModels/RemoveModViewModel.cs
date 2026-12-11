using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Mods.Library;
using DAORework.Application.Profiles;
using DAORework.Core.Mods.Library;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>Remove from Library</i> on any mod (ADR-0039, P2.6-81): the preview says what goes, a mod that is on is turned off
/// through the usual change, and only then is it removed.
/// </summary>
public sealed partial class RemoveModViewModel : PageViewModel
{
    private readonly GetProfile _getProfile;
    private readonly PlanRemoveMod _plan;
    private readonly CopyRemoval _removal;
    private string? _profileName;
    private (RemoveModPreview Preview, PlanRemoveModRequest Request)? _pending;

    public RemoveModViewModel(GetProfile getProfile, PlanRemoveMod plan, CopyRemoval removal, ILogger<RemoveModViewModel> logger)
        : base(logger)
    {
        _getProfile = getProfile;
        _plan = plan;
        _removal = removal;
    }

    /// <summary>Gets or sets what runs afterwards, such as reading the Library again.</summary>
    public Func<CancellationToken, Task>? AfterChangeAsync { get; set; }

    public PlanPreview Preview { get; } = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
    public partial bool CanRemove { get; set; }

    /// <summary>Points at the profile a mod that is on can be turned off in. A preview made for another one no longer applies.</summary>
    public void Load(string? profileName)
    {
        _profileName = profileName;
        Clear();
        ReportSuccess(string.Empty);
    }

    [RelayCommand]
    private Task PlanRemoveAsync(LibraryModRow row, CancellationToken cancellationToken) => GuardAsync(
        async token =>
        {
            Clear();
            ReportSuccess(string.Empty);
            var folders = await ProfileDocuments.FoldersAsync(_getProfile, _profileName, token);
            var request = new PlanRemoveModRequest(row.Id, folders.IsSuccess ? folders.Value.Documents : null, folders.IsSuccess ? folders.Value.Install : null);
            if ((await Task.Run(() => _plan.ExecuteAsync(request, token), token)).TryGetValue(out var preview, out var error))
            {
                Show(preview, request);
            }
            else
            {
                ReportError(error);
            }
        },
        cancellationToken);

    [RelayCommand(CanExecute = nameof(CanRemove))]
    private Task RemoveAsync(CancellationToken cancellationToken) => GuardAsync(
        async token =>
        {
            if (_pending is not { } pending)
            {
                return;
            }

            if (await ChangedAsync(pending, token))
            {
                return;
            }

            var plan = pending.Preview.Plan;
            var name = ModDisplayName.For(plan.Removing.Mod.Name);
            Clear();
            var failed = await _removal.RunAsync(RemoveModWords.Title(name), pending.Preview.TurnOff, pending.Request.DocumentsDirectory, [plan.Removing.Mod.Id], token);
            if (AfterChangeAsync is { } refresh)
            {
                await refresh(token);
            }

            if (failed is { } error)
            {
                ReportError(error);
            }
            else
            {
                ReportSuccess(RemoveModWords.Done(name, plan.BytesFreed, _removal.GoesToRecycleBin));
            }
        },
        cancellationToken);

    [RelayCommand]
    private void Cancel() => Clear();

    /// <summary>
    /// Plans again, since the window stays usable under the preview: a mod turned on since, or one that runs inside the game
    /// and was turned on in its own preview, shows the new preview instead of going.
    /// </summary>
    /// <returns>Whether the preview was shown again, or an error, so nothing goes.</returns>
    private async Task<bool> ChangedAsync((RemoveModPreview Preview, PlanRemoveModRequest Request) pending, CancellationToken cancellationToken)
    {
        if (!(await Task.Run(() => _plan.ExecuteAsync(pending.Request, cancellationToken), cancellationToken)).TryGetValue(out var fresh, out var error))
        {
            Clear();
            ReportError(error);
            return true;
        }

        if (fresh.Plan.Problems.Count == 0 && (fresh.TurnOff is null) == (pending.Preview.TurnOff is null))
        {
            return false;
        }

        Clear();
        Show(fresh, pending.Request);
        Preview.Notes.Insert(0, RemoveModWords.Changed);
        return true;
    }

    private void Show(RemoveModPreview preview, PlanRemoveModRequest request)
    {
        var plan = preview.Plan;
        var title = RemoveModWords.Title(ModDisplayName.For(plan.Removing.Mod.Name));
        var summary = KeepCopyWords.Space(plan.BytesFreed, _removal.GoesToRecycleBin);
        if (preview.TurnOff is { } turnOff)
        {
            Preview.Show(title, turnOff, summary);
        }
        else
        {
            Preview.Title = title;
            Preview.Summary = summary;
        }

        Preview.Lines.Insert(0, KeepCopyWords.Line(plan.Removing));
        foreach (var problem in plan.Problems)
        {
            Preview.Problems.Add(problem);
        }

        Preview.Notes.Insert(0, RemoveModWords.Warning(_removal.GoesToRecycleBin));
        if (preview.TurnOff is not null)
        {
            Preview.Notes.Insert(0, RemoveModWords.TurnedOffFirst);
        }

        _pending = (preview, request);
        CanRemove = plan.Problems.Count == 0 && preview.TurnOff is not { IsBlocked: true };
    }

    private void Clear()
    {
        _pending = null;
        Preview.Clear();
        CanRemove = false;
    }
}
