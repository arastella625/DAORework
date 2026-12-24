using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Mods.Apply;
using DAORework.Application.Mods.Changes;
using DAORework.Core.Common;
using DAORework.Core.Mods.Apply;
using DAORework.Core.Mods.Backups;
using DAORework.Core.Mods.Planning;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// What the window offers for a folder DAORework changes through the plan, backup and journal path (the documents
/// folder for mods, the install folder for fixes, ADR-0013): the backups to roll back to, each asked for once more
/// before anything is put back, and the way out of a change that did not finish. As <c>recover</c> does in the CLI, with
/// the same use case. An undo takes every change made since too (<see cref="UndoChangesTo"/>), which the CLI's
/// <c>rollback</c> doesn't yet (#410).
/// </summary>
public abstract partial class RecoverableChangesViewModel : PageViewModel
{
    private const int MaxBackups = 10;

    private readonly ChangeInProgress _change;
    private (string Folder, BackupRow Backup, IReadOnlyList<BackupRow> Chain)? _pending;

    protected RecoverableChangesViewModel(ChangeInProgress change, ILogger logger)
        : base(logger)
    {
        _change = change;
    }

    /// <summary>Raised once a change has been undone, or one that stopped has been put back.</summary>
    public event EventHandler<ChangeUndoneEventArgs>? Undone;

    /// <summary>
    /// Raised once the changes are read again after a rollback or a recovery, before anything else is: its list is whole.
    /// </summary>
    public event EventHandler? Reread;

    /// <summary>Gets or sets what runs after a rollback or a recovery, such as reading another panel again.</summary>
    public Func<CancellationToken, Task>? AfterChangeAsync { get; set; }

    /// <summary>
    /// Gets or sets what happens once an undo is confirmed and before it starts, on the window's thread, given the
    /// changes it takes, newest first: History lifts the bars off their doors (ADR-0066 §5).
    /// </summary>
    public Func<IReadOnlyList<BackupRow>, Task>? BeforeUndoAsync { get; set; }

    /// <summary>Gets the backups, most recent first.</summary>
    public ObservableCollection<BackupRow> Backups { get; } = [];

    [ObservableProperty]
    public partial string? ProfileName { get; set; }

    [ObservableProperty]
    public partial bool ChangeUnfinished { get; set; }

    /// <summary>Gets what is being asked, on a sheet over the window, or null.</summary>
    [ObservableProperty]
    public partial ChangeQuestion? Question { get; private set; }

    /// <summary>Gets what a rollback brings back, said before it is confirmed.</summary>
    protected abstract string RollbackConsequence { get; }

    /// <summary>Gets what an undo of more than one change leaves alone, such as <i>Your fixes and saves don't change</i>.</summary>
    protected abstract string OthersStay { get; }

    public Task LoadAsync(string? profileName, CancellationToken cancellationToken = default)
    {
        ProfileName = profileName;
        ClearPending();
        ReportSuccess(string.Empty);
        return RefreshAsync(cancellationToken);
    }

    /// <summary>Reads the folder's record, journal and backups again.</summary>
    public Task RefreshAsync(CancellationToken cancellationToken = default) => GuardAsync(ReadAsync, cancellationToken);

    /// <summary>The folder the changes are made in, which the profile must name.</summary>
    protected abstract Task<Result<string>> FolderAsync(CancellationToken cancellationToken);

    /// <summary>Reads the status into the panel; a folder the profile does not name has nothing to show, which is not an error.</summary>
    protected abstract Task ReadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Shows the backups that record what was active before them, most recent first, as <see cref="BackupRow.From"/>
    /// words them. What came after a backup's change is what the next newer one had before it, and for the newest, what
    /// is active now (P2.5-19).
    /// </summary>
    protected void ShowBackups(IReadOnlyList<DeploymentBackup> backups, IReadOnlyList<string> active, DeploymentRecord? record, ChangeWords words, Func<string, string> name, string none)
    {
        ArgumentNullException.ThrowIfNull(backups);
        Backups.Clear();
        DeploymentRecord? after = (record ?? DeploymentRecord.Empty) with { ActiveModIds = active };

        // An unfinished change isn't in the record yet, and recovering it needs its row: its backup is the newest.
        var made = ChangeUnfinished && backups is [var newest, ..] ? (record ?? DeploymentRecord.Empty) with { BackupId = newest.Id } : record;
        foreach (var backup in StandingChanges.Of(backups, made))
        {
            if (Backups.Count == MaxBackups)
            {
                break;
            }

            if (BackupRow.From(backup, after, words, name, none) is { } row)
            {
                Backups.Add(row);
            }

            after = backup.PreviousRecord;
        }
    }

    // Concurrent, so the button that asked keeps the keyboard's focus and the sheet can give it back.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task RollBackToAsync(BackupRow backup, CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                ClearPending();
                if (!(await FolderAsync(token)).TryGetValue(out var folder, out var error))
                {
                    ReportError(error);
                    return;
                }

                // It takes every change made here since, newest first (P2.11-11), and names each.
                var chain = UndoChain.Of(Backups, backup);
                _pending = (folder, backup, chain);
                var what = backup.Change is null ? $"the change backed up as {backup.Id}" : $"\u201c{backup.Change}\u201d";
                Question = chain.Count == 1
                    ? new ChangeQuestion("Undo", $"Undo back to before {what}? The files it changed are put back as they were, and {RollbackConsequence}", "Undo", "Keep it", ConfirmRollbackCommand)
                    : new ChangeQuestion(UndoWords.Title(chain.Count), UndoWords.Each(chain, OthersStay), "Undo", "Keep it", ConfirmRollbackCommand);
                ReportSuccess(string.Empty);
            },
            cancellationToken);

    [RelayCommand]
    private Task ConfirmRollbackAsync(CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                if (_pending is not { } pending)
                {
                    return;
                }

                ClearPending();
                var chain = pending.Chain;
                Func<Task>? lift = BeforeUndoAsync is { } before ? () => before(chain) : null;
                var result = await _change.UndoAsync(new UndoChangesToRequest(pending.Folder, pending.Backup.Id, chain[0].Id), chain.Count, lift, token);
                if (result.IsSuccess)
                {
                    Undone?.Invoke(this, new ChangeUndoneEventArgs(chain.Count == 1 ? pending.Backup.Change ?? "a change" : $"{chain.Count} changes", chain.Count, result.Value.LeftInPlace));
                }

                await AfterAsync(token);
                if (!result.TryGetValue(out var report, out var error))
                {
                    ReportError(error with { Message = $"Couldn't undo it: {error.Message}" });
                    return;
                }

                var left = report.LeftInPlace.Count == 0 ? string.Empty : $" Left as they are, since they changed afterwards: {string.Join(", ", report.LeftInPlace)}.";
                ReportSuccess($"Undone: {Counted.Of(report.Restored, "file")} put back, {report.Removed} removed.{left}");
            },
            cancellationToken);

    [RelayCommand]
    private void CancelRollback()
    {
        ClearPending();
        ReportSuccess("Nothing was changed.");
    }

    [RelayCommand]
    private void AskToFinish() =>
        Question = new ChangeQuestion("Finish it", "The files it hadn't got to are put in place. Then everything can change again.", "Finish it", "Cancel", FinishInterruptedCommand);

    [RelayCommand]
    private void AskToPutBack() =>
        Question = new ChangeQuestion("Put it back", "Every file is put back as it was before the change. Then everything can change again.", "Put it back", "Cancel", RollBackInterruptedCommand);

    [RelayCommand]
    private Task FinishInterruptedAsync(CancellationToken cancellationToken) => RecoverAsync(RecoveryChoice.Finish, cancellationToken);

    [RelayCommand]
    private Task RollBackInterruptedAsync(CancellationToken cancellationToken) => RecoverAsync(RecoveryChoice.RollBack, cancellationToken);

    private Task RecoverAsync(RecoveryChoice choice, CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                ClearPending();
                if (!(await FolderAsync(token)).TryGetValue(out var folder, out var error))
                {
                    ReportError(error);
                    return;
                }

                var result = await _change.RecoverAsync(new RecoverModPlanRequest(folder, choice), token);
                if (result.IsSuccess && choice == RecoveryChoice.RollBack)
                {
                    Undone?.Invoke(this, new ChangeUndoneEventArgs(null));
                }

                await AfterAsync(token);
                if (!result.TryGetValue(out var report, out error))
                {
                    ReportError(error with { Message = $"Couldn't settle the unfinished change: {error.Message}" });
                    return;
                }

                ReportSuccess(choice == RecoveryChoice.Finish
                    ? "Finished the change that was cut short."
                    : "Undid the change that was cut short. Your game is as it was before it.");
            },
            cancellationToken);

    private async Task AfterAsync(CancellationToken cancellationToken)
    {
        await ReadAsync(cancellationToken);
        Reread?.Invoke(this, EventArgs.Empty);
        if (AfterChangeAsync is not null)
        {
            await AfterChangeAsync(cancellationToken);
        }
    }

    private void ClearPending()
    {
        _pending = null;
        Question = null;
    }
}
