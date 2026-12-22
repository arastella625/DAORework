using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Saves;
using DAORework.Core.Common;
using DAORework.Core.Saves;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// Saves (M5): how many saves aren't backed up, with <i>Back up now</i>, then the backups, newest first, with how many
/// to keep. With none yet, the blank ledger asks for the first. Each backup's saves can be put back (ADR-0068), and while
/// one of those hasn't finished, nothing else here can start.
/// </summary>
public sealed partial class SavesPageViewModel : PageViewModel
{
    private readonly BackupSaves _backupSaves;
    private readonly SavesReading _reading;
    private readonly OpenSaveBackupsFolder _openFolder;
    private int _reads;

    public SavesPageViewModel(BackupSaves backupSaves, SavesReading reading, OpenSaveBackupsFolder openFolder, SavesHistoryViewModel history, ILogger<SavesPageViewModel> logger)
        : base(logger)
    {
        _backupSaves = backupSaves;
        _reading = reading;
        _openFolder = openFolder;
        History = history;
        history.PutBack.AfterChangeAsync = token => GuardAsync(ReloadAsync, token);
        history.PutBack.WaitForAsync = () => Task.WhenAny(BackUpCommand.ExecutionTask ?? Task.CompletedTask); // WhenAny: one that failed has still ended.
    }

    /// <summary>Gets how many backups can be kept, as the mock offers them.</summary>
    public static IReadOnlyList<int> KeepChoices { get; } = [5, SaveBackupRetention.DefaultKeepLatest, 25, 100];

    public ObservableCollection<SaveBackupRow> Backups { get; } = [];

    /// <summary>Gets the times saves were put back, which History shows, and whether the last one stopped.</summary>
    public SavesHistoryViewModel History { get; }

    /// <summary>Gets what puts a backup's saves back, once its sheet is agreed to.</summary>
    public SavesPutBackViewModel PutBack => History.PutBack;

    [ObservableProperty]
    public partial string? ProfileName { get; set; }

    /// <summary>Gets or sets how many backups to keep: older ones go when the next backup is made.</summary>
    [ObservableProperty]
    public partial int KeepLatest { get; set; } = SaveBackupRetention.DefaultKeepLatest;

    /// <summary>Gets the saves counted against the newest backup, or null before they are read.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Headline), nameof(Words), nameof(ShowsState), nameof(NoBackupsYet))]
    public partial SavesNotBackedUp? Count { get; private set; }

    /// <summary>Gets a value indicating whether a backup is being made: the progress band runs meanwhile.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Headline), nameof(Words), nameof(ShowsState), nameof(NoBackupsYet))]
    public partial bool IsBackingUp { get; private set; }

    /// <summary>Gets a value indicating whether the newest backup was made on this page just now.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Words))]
    public partial bool JustBackedUp { get; private set; }

    /// <summary>Gets a value indicating whether the card saying how the saves stand is shown.</summary>
    public bool ShowsState => IsBackingUp || Count is { HasBackups: true };

    /// <summary>Gets a value indicating whether the blank ledger is shown, as there's no backup yet.</summary>
    public bool NoBackupsYet => !IsBackingUp && Count is { HasBackups: false };

    public string? Headline => SavesWords.Headline(IsBackingUp, Count);

    public string? Words => SavesWords.Words(IsBackingUp, Count, JustBackedUp);

    public Task LoadAsync(string? profileName, CancellationToken cancellationToken = default)
    {
        ProfileName = profileName;
        History.Load(profileName);
        Backups.Clear();
        (Count, JustBackedUp) = (null, false);
        ReportSuccess(string.Empty);
        return profileName is null ? Task.CompletedTask : RefreshAsync(cancellationToken);
    }

    [RelayCommand]
    private Task BackUpAsync(CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                if (ProfileName is null)
                {
                    return;
                }

                var request = new BackupSavesRequest(ProfileName, KeepLatest);
                IsBackingUp = true;
                Result<SaveBackupResult> backedUp;
                try
                {
                    backedUp = await Task.Run(() => _backupSaves.ExecuteAsync(request, token), token);
                }
                finally
                {
                    IsBackingUp = false;
                }

                if (!backedUp.TryGetValue(out var result, out var error))
                {
                    ReportError(error);
                    return;
                }

                await ReloadAsync(token);
                JustBackedUp = true;
                ReportBackedUp(result);
            },
            cancellationToken);

    /// <summary>Reads the backups and the saves again: the page asks each time it's shown, as a game may have saved since.</summary>
    [RelayCommand]
    private Task RefreshAsync(CancellationToken cancellationToken) => GuardAsync(ReloadAsync, cancellationToken);

    [RelayCommand]
    private Task OpenFolderAsync(CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                if (ProfileName is null)
                {
                    return;
                }

                var request = new ListSaveBackupsRequest(ProfileName); // Read here, on the window's thread.
                if ((await Task.Run(() => _openFolder.ExecuteAsync(request, token), token)).Error is { } error)
                {
                    ReportError(error);
                }
            },
            cancellationToken);

    private void ReportBackedUp(SaveBackupResult result)
    {
        var removed = result.Deleted.Count == 0 ? string.Empty : $"Removed {Counted.Of(result.Deleted.Count, "older backup")}, to keep the newest {KeepLatest}.";
        if (SavesWords.LeftOut(result.LeftOut) is { } leftOut)
        {
            ReportStatus($"{leftOut} {removed}".TrimEnd()); // It stays, as it names files.
        }
        else
        {
            ReportSuccess(removed);
        }
    }

    private async Task ReloadAsync(CancellationToken cancellationToken)
    {
        if (ProfileName is null)
        {
            return;
        }

        var request = new ListSaveBackupsRequest(ProfileName); // Read here, on the window's thread.
        var read = ++_reads;
        await History.RefreshAsync(cancellationToken);
        var (listed, counted) = await _reading.ReadAsync(request, cancellationToken);
        if (read != _reads)
        {
            return; // A later read, such as a backup's own, has started: what this one saw is older.
        }

        if (!listed.TryGetValue(out var backups, out var listError))
        {
            ReportError(listError);
            return;
        }

        Backups.Clear();
        foreach (var backup in backups)
        {
            Backups.Add(new SaveBackupRow(backup));
        }

        // The backups still show when the saves can't all be counted; the card waits for a count it can trust.
        (Count, JustBackedUp) = (counted.Error is null ? counted.Value : null, false);
        if (counted.Error is { } countError)
        {
            ReportError(countError);
        }
    }
}
