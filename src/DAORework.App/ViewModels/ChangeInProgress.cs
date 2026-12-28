using CommunityToolkit.Mvvm.ComponentModel;
using DAORework.Application.Mods.Apply;
using DAORework.Application.Mods.Changes;
using DAORework.Core.Common;
using DAORework.Core.Mods.Apply;
using DAORework.Core.Mods.Backups;

namespace DAORework.App.ViewModels;

/// <summary>
/// The change running now, shared by the whole window (P2.6-22). A big change takes minutes, so the window says how far
/// it has got and lets nothing else start until it ends: a second change would only find the first one's journal.
/// </summary>
public sealed partial class ChangeInProgress : ObservableObject
{
    private const string StayOpen = "Leave DAORework open until this finishes.";

    private readonly ApplyModPlan _apply;
    private readonly UndoChangesTo _undo;
    private readonly RecoverModPlan _recover;

    public ChangeInProgress(ApplyModPlan apply, UndoChangesTo undo, RecoverModPlan recover)
    {
        _apply = apply;
        _undo = undo;
        _recover = recover;
    }

    /// <summary>Gets or sets what a change waits for before it starts, such as a check that is reading the same files.</summary>
    public Func<Task>? BeforeWorkAsync { get; set; }

    [ObservableProperty]
    public partial bool IsRunning { get; private set; }

    [ObservableProperty]
    public partial string? Title { get; private set; }

    [ObservableProperty]
    public partial string? Detail { get; private set; }

    /// <summary>Gets how far it has got, out of 100.</summary>
    [ObservableProperty]
    public partial double Percent { get; private set; }

    /// <summary>Gets a value indicating whether the steps have started, so how far it has got is known. Until then, the backup is being taken.</summary>
    [ObservableProperty]
    public partial bool HasSteps { get; private set; }

    /// <summary>Gets a value indicating whether the last change put something in place, known as <see cref="IsRunning"/> ends; an undo doesn't.</summary>
    public bool WentIn { get; private set; }

    /// <summary>Applies a plan, showing <paramref name="title"/> and how far it has got.</summary>
    public Task<Result<ApplyReport>> ApplyAsync(string title, ApplyModPlanRequest request, CancellationToken cancellationToken = default) =>
        ApplyAsync(title, request, () => Task.FromResult(Result.Success()), cancellationToken);

    /// <summary>Applies a plan once <paramref name="check"/> passes, with the window locked from the check on.</summary>
    public Task<Result<ApplyReport>> ApplyAsync(string title, ApplyModPlanRequest request, Func<Task<Result>> check, CancellationToken cancellationToken = default) =>
        RunAsync(title, async progress => (await check()).Error is { } stale
            ? Result.Failure<ApplyReport>(stale)
            : Note(await _apply.ExecuteAsync(request with { Progress = progress }, cancellationToken)));

    /// <summary>
    /// Undoes a change, and the <paramref name="changes"/> - 1 made to its folder since (P2.11-11). Their steps aren't
    /// counted, so the window only says it is working. <paramref name="first"/> runs before it on the window's thread, as
    /// History's bars lift off their doors.
    /// </summary>
    public Task<Result<RestoreReport>> UndoAsync(UndoChangesToRequest request, int changes, Func<Task>? first = null, CancellationToken cancellationToken = default) =>
        RunAsync(changes == 1 ? "Undoing this change" : $"Undoing {changes} changes", _ => _undo.ExecuteAsync(request, cancellationToken), first);

    /// <summary>Settles a change that did not finish. Its steps aren't counted either.</summary>
    public Task<Result<ApplyReport>> RecoverAsync(RecoverModPlanRequest request, CancellationToken cancellationToken = default) =>
        RunAsync("Sorting out the last change", async _ =>
        {
            var result = await _recover.ExecuteAsync(request, cancellationToken);
            return request.Choice == RecoveryChoice.Finish ? Note(result) : result;
        });

    /// <summary>Runs <paramref name="work"/> as the change in progress, however it ends, after <paramref name="first"/> if there is one.</summary>
    public async Task<T> RunAsync<T>(string title, Func<IProgress<ChangeSteps>, Task<T>> work, Func<Task>? first = null)
    {
        ArgumentNullException.ThrowIfNull(work);
        Title = title;
        Detail = StayOpen;
        Percent = 0;
        HasSteps = false;
        WentIn = false;
        IsRunning = true;
        try
        {
            if (BeforeWorkAsync is { } before)
            {
                await before();
            }

            if (first is not null)
            {
                await first();
            }

            var progress = new Progress<ChangeSteps>(Show); // Made here, so its reports come back to the window.
            return await Task.Run(() => work(progress)); // Off the window's thread (ADR-0061).
        }
        finally
        {
            IsRunning = false;
        }
    }

    private Result<ApplyReport> Note(Result<ApplyReport> result)
    {
        WentIn = result.IsSuccess;
        return result;
    }

    // A report posted just before the end can arrive after it.
    private void Show(ChangeSteps steps)
    {
        if (IsRunning)
        {
            HasSteps = true;
            Percent = 100.0 * steps.Done / steps.Total;
            Detail = $"{steps.Done} of {steps.Total} done. {StayOpen}";
        }
    }
}
