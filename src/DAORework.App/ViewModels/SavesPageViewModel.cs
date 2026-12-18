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
/// to keep. With none yet, the blank ledger asks for the first. The saves folder is only ever read.
/// </summary>
public sealed partial class SavesPageViewModel : PageViewModel
{
    private readonly BackupSaves _backupSaves;
    private readonly ListSaveBackups _listSaveBackups;
    private readonly CountSavesNotBackedUp _count;
    private readonly OpenSaveBackupsFolder _openFolder;

    public SavesPageViewModel(BackupSaves backupSaves, ListSaveBackups listSaveBackups, CountSavesNotBackedUp count, OpenSaveBackupsFolder openFolder, ILogger<SavesPageViewModel> logger)
        : base(logger)
    {
        _backupSaves = backupSaves;
        _listSaveBackups = listSaveBackups;
        _count = count;
        _openFolder = openFolder;
    }

    /// <summary>Gets how many backups can be kept, as the mock offers them.</summary>
    public static IReadOnlyList<int> KeepChoices { get; } = [5, SaveBackupRetention.DefaultKeepLatest, 25, 100];

    public ObservableCollection<SaveBackupRow> Backups { get; } = [];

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

    public string? Headline => (IsBackingUp, Count) switch
    {
        (true, _) => "Backing up your saves",
        (_, { HasBackups: false } or null) => null,
        (_, { NotBackedUp: 0 }) => "Your saves are backed up",
        (_, { NotBackedUp: 1 }) => "1 save isn't backed up",
        (_, { NotBackedUp: var n }) => $"{n} saves aren't backed up",
    };

    public string? Words => (IsBackingUp, Count, JustBackedUp) switch
    {
        (true, _, _) => "This takes a moment.",
        (_, { HasBackups: false } or null, _) => null,
        (_, { Saves: 0 }, _) => "There are no saves in your game's folder now. Your backups still have them.",
        (_, { NotBackedUp: > 0 }, _) => "You've played since your newest backup.",
        (_, { Saves: 1 }, true) => "Your one save, just now.",
        (_, { Saves: 1 }, false) => "Your one save is in your newest backup.",
        (_, { Saves: var n }, true) => $"All {n} of them, just now.",
        (_, { Saves: var n }, false) => $"All {n} of them are in your newest backup.",
    };

    public Task LoadAsync(string? profileName, CancellationToken cancellationToken = default)
    {
        ProfileName = profileName;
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
                ReportSuccess(result.Deleted.Count == 0 ? string.Empty : $"Removed {Counted.Of(result.Deleted.Count, "older backup")}, to keep the newest {KeepLatest}.");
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
                if (ProfileName is { } profile && (await _openFolder.ExecuteAsync(new ListSaveBackupsRequest(profile), token)).Error is { } error)
                {
                    ReportError(error);
                }
            },
            cancellationToken);

    private async Task ReloadAsync(CancellationToken cancellationToken)
    {
        if (ProfileName is null)
        {
            return;
        }

        var request = new ListSaveBackupsRequest(ProfileName); // Read here, on the window's thread.
        var listed = await Task.Run(() => _listSaveBackups.ExecuteAsync(request, cancellationToken), cancellationToken);
        var counted = await Task.Run(() => _count.ExecuteAsync(request, cancellationToken), cancellationToken);
        if ((listed.Error ?? counted.Error) is { } error)
        {
            ReportError(error);
            return;
        }

        Backups.Clear();

        // No error, so a value.
        foreach (var backup in listed.Value!)
        {
            Backups.Add(new SaveBackupRow(backup));
        }

        Count = counted.Value;
        JustBackedUp = false;
    }
}
