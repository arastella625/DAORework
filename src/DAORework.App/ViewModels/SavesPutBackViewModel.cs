using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Saves;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Apply;
using DAORework.Core.Saves;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// Putting saves back from a backup, undoing that, and the two ways out of one that stopped (ADR-0068): each asks on a
/// sheet first, saying what it does, and runs as the window's change in progress, so nothing else starts meanwhile and
/// pressing again does nothing.
/// </summary>
public sealed partial class SavesPutBackViewModel : PageViewModel
{
    private readonly PlanSavesPutBack _plan;
    private readonly PutSavesBack _putBack;
    private readonly SavesSettling _settling;
    private readonly ChangeInProgress _change;
    private Func<CancellationToken, Task>? _agreed; // What the sheet's main button does.
    private int _asked; // One more each time the sheet closes, so a preview still being worked out then is dropped.

    public SavesPutBackViewModel(PlanSavesPutBack plan, PutSavesBack putBack, SavesSettling settling, ChangeInProgress change, ILogger<SavesPutBackViewModel> logger)
        : base(logger)
    {
        _plan = plan;
        _putBack = putBack;
        _settling = settling;
        _change = change;
    }

    /// <summary>Raised once a put-back has been undone, with what History says of it.</summary>
    public event EventHandler<string>? Undone;

    /// <summary>Gets or sets what runs after the saves were, or may have been, written: reading Saves and History again.</summary>
    public Func<CancellationToken, Task>? AfterChangeAsync { get; set; }

    /// <summary>Gets or sets what has to end first: a backup being made reads the files this writes.</summary>
    public Func<Task>? WaitForAsync { get; set; }

    /// <summary>Gets or sets what happens once an undo is agreed to and before it starts, given the backup it goes back to: History lifts the bar off its door (ADR-0066 §5).</summary>
    public Func<string, Task>? BeforeUndoAsync { get; set; }

    [ObservableProperty]
    public partial string? ProfileName { get; private set; }

    /// <summary>Gets what is being asked, on a sheet over the window, or null.</summary>
    [ObservableProperty]
    public partial SavesQuestion? Question { get; private set; }

    [ObservableProperty]
    public partial bool ShowDetails { get; set; }

    public void Load(string? profileName)
    {
        ProfileName = profileName;
        Close();
        ReportSuccess(string.Empty);
    }

    [RelayCommand]
    private Task AskToPutBackAsync(SaveBackupRow backup, CancellationToken cancellationToken) => AskAsync(backup.Backup.FileName, isUndo: false, cancellationToken);

    [RelayCommand]
    private Task AskToUndoAsync(SavesPutBackRow change, CancellationToken cancellationToken) => AskAsync(change.Change.BeforeFile, isUndo: true, cancellationToken);

    [RelayCommand]
    private void AskToFinish() => AskToSettle(RecoveryChoice.Finish);

    [RelayCommand]
    private void AskToGoBack() => AskToSettle(RecoveryChoice.RollBack);

    [RelayCommand]
    private void AskToKeep(SavesStuck stuck)
    {
        if (ProfileName is { } profile)
        {
            ReportSuccess(string.Empty);
            (Question, _agreed) = (SavesPutBackWords.Question(stuck), token => KeepAsync(profile, token));
        }
    }

    [RelayCommand]
    private Task ConfirmAsync(CancellationToken cancellationToken)
    {
        var agreed = _agreed;
        Close();
        return agreed is null ? Task.CompletedTask : GuardAsync(agreed, cancellationToken);
    }

    [RelayCommand]
    private void Cancel()
    {
        var hadSomethingToDo = Question?.HasSomethingToDo == true;
        Close();
        ReportSuccess(hadSomethingToDo ? "Nothing was changed." : string.Empty);
    }

    private async Task AskAsync(string backupFile, bool isUndo, CancellationToken cancellationToken)
    {
        var asked = _asked;
        await GuardAsync(
            async token =>
            {
                ReportSuccess(string.Empty);
                if (ProfileName is not { } profile)
                {
                    return;
                }

                await WaitAsync();
                var planned = await PlanAsync(new PlanSavesPutBackRequest(profile, backupFile, isUndo), token);
                if (asked != _asked)
                {
                    return; // Another profile was chosen meanwhile.
                }

                if (planned.TryGetValue(out var plan, out var error))
                {
                    Show(profile, plan);
                }
                else
                {
                    ReportError(error);
                }
            },
            cancellationToken);
    }

    private void AskToSettle(RecoveryChoice choice)
    {
        if (ProfileName is { } profile)
        {
            ReportSuccess(string.Empty);
            (Question, _agreed) = (SavesPutBackWords.Question(choice), token => SettleAsync(profile, choice, token));
        }
    }

    private void Show(string profile, SavesPutBackPlan plan) =>
        (Question, _agreed) = (SavesPutBackWords.Question(plan), !plan.HasSomethingToDo ? null : token => PutBackAsync(profile, plan, token));

    private async Task PutBackAsync(string profile, SavesPutBackPlan plan, CancellationToken cancellationToken)
    {
        await WaitAsync();
        var result = await _change.RunAsync(
            SavesPutBackWords.Running(plan.IsUndo),
            progress => _putBack.ExecuteAsync(new PutSavesBackRequest(profile, plan) { Progress = progress }, cancellationToken),
            plan.IsUndo && BeforeUndoAsync is { } before ? () => before(plan.BackupFile) : null);
        await AfterAsync(cancellationToken);
        if (result.TryGetValue(out var done, out var error))
        {
            ReportSuccess(SavesPutBackWords.Done(done));
            if (plan.IsUndo)
            {
                Undone?.Invoke(this, SavesPutBackWords.DoneInHistory(done));
            }

            return;
        }

        // Nothing was written yet when these can be previewed again, so the player goes on from where they were.
        if (error.Code is DiagnosticCodes.SavePutBackChanged or DiagnosticCodes.SavePutBackGameRunning
            && (await PlanAsync(new PlanSavesPutBackRequest(profile, plan.BackupFile, plan.IsUndo), cancellationToken)).TryGetValue(out var again, out _)
            && ProfileName == profile)
        {
            Show(profile, again);
        }

        ReportError(error);
    }

    private async Task SettleAsync(string profile, RecoveryChoice choice, CancellationToken cancellationToken)
    {
        await WaitAsync();
        var result = await _change.RunAsync(
            SavesPutBackWords.Running(choice == RecoveryChoice.RollBack),
            _ => _settling.SettleAsync(profile, choice, cancellationToken));
        await AfterAsync(cancellationToken);
        if (result.TryGetValue(out var done, out var error))
        {
            ReportSuccess(SavesPutBackWords.Settled(choice, done));
        }
        else
        {
            ReportError(error);
        }
    }

    private async Task KeepAsync(string profile, CancellationToken cancellationToken)
    {
        var kept = await Task.Run(() => _settling.KeepAsync(profile, cancellationToken), cancellationToken);
        await AfterAsync(cancellationToken);
        if (kept.Error is { } error)
        {
            ReportError(error);
        }
        else
        {
            ReportSuccess(SavesPutBackWords.Kept);
        }
    }

    // Off the window's thread (ADR-0061): every file of the backup is read.
    private Task<Result<SavesPutBackPlan>> PlanAsync(PlanSavesPutBackRequest request, CancellationToken cancellationToken) =>
        Task.Run(() => _plan.ExecuteAsync(request, cancellationToken), cancellationToken);

    private Task WaitAsync() => WaitForAsync?.Invoke() ?? Task.CompletedTask;

    private Task AfterAsync(CancellationToken cancellationToken) => AfterChangeAsync?.Invoke(cancellationToken) ?? Task.CompletedTask;

    private void Close()
    {
        _asked++;
        (Question, _agreed, ShowDetails) = (null, null, false);
    }
}
