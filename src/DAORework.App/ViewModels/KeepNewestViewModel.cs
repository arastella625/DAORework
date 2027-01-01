using CommunityToolkit.Mvvm.ComponentModel;
using DAORework.Application.Preferences;
using DAORework.Application.Saves;
using DAORework.Core.Common;
using DAORework.Core.Saves;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>Keep the newest</i> on Saves: how many backups to keep, remembered for the whole app, and the backup that keeps to
/// it. A backup waits until the choice has been read, as it takes away the ones past it.
/// </summary>
public sealed partial class KeepNewestViewModel(BackupSaves backupSaves, GetPreferences getPreferences, SetBackupsKept setBackupsKept, ILogger<KeepNewestViewModel> logger)
    : PageViewModel(logger)
{
    private Task _loading = Task.CompletedTask;
    private bool _picked;

    /// <summary>Gets how many can be kept, fewest first, as the mock offers them.</summary>
    public static IReadOnlyList<int> Choices { get; } = [5, SaveBackupRetention.DefaultKeepLatest, 25, 100];

    /// <summary>Gets or sets how many backups to keep: older ones go when the next backup is made.</summary>
    public int Latest
    {
        get
        {
            return Kept;
        }

        set
        {
            if (value > 0 && value != Kept)
            {
                (Kept, _picked) = (value, true);
                Saving = SaveAsync(Saving);
            }
        }
    }

    /// <summary>Gets the last pick's save.</summary>
    public Task Saving { get; private set; } = Task.CompletedTask;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Latest))]
    private partial int Kept { get; set; } = SaveBackupRetention.DefaultKeepLatest;

    /// <summary>Reads the choice, once at the start. A preferences file that can't be read keeps the most, so no backup goes that was meant to stay.</summary>
    public Task LoadAsync(CancellationToken cancellationToken = default) =>
        _loading = GuardAsync(
            async token =>
            {
                var read = await Task.Run(() => getPreferences.ExecuteAsync(new GetPreferencesRequest(), token), token);

                // A pick made meanwhile stands.
                if (!_picked)
                {
                    Kept = read.TryGetValue(out var preferences, out _) ? Offered(preferences.BackupsKept) : Choices[^1];
                }
            },
            cancellationToken);

    /// <summary>Backs the saves up off the window's thread (ADR-0061), keeping as many backups as chosen.</summary>
    public async Task<Result<SaveBackupResult>> BackUpAsync(string profileName, CancellationToken cancellationToken)
    {
        await _loading;
        var request = new BackupSavesRequest(profileName, Latest);
        return await Task.Run(() => backupSaves.ExecuteAsync(request, cancellationToken), cancellationToken);
    }

    // A number written into the file by hand becomes the next one offered, never fewer than it asks for where one is.
    private static int Offered(int? kept) =>
        kept is { } wanted ? Choices.FirstOrDefault(choice => choice >= wanted, Choices[^1]) : SaveBackupRetention.DefaultKeepLatest;

    // Each save waits for the one before and saves the latest pick, so quick picks keep the last one.
    private Task SaveAsync(Task before) =>
        GuardAsync(
            async token =>
            {
                await before;
                if ((await Task.Run(() => setBackupsKept.ExecuteAsync(Kept, token), token)).Error is { } error)
                {
                    ReportError(error);
                    return;
                }

                ReportStatus(string.Empty); // An earlier pick's error is over.
            },
            CancellationToken.None);
}
