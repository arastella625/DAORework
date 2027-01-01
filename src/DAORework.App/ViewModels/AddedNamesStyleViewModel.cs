using CommunityToolkit.Mvvm.ComponentModel;
using DAORework.Application.Preferences;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// Whether the names of what a mod adds show tidied, the default, or as its files write them (ADR-0069 §2, the owner,
/// 2026-12-19), for every mod's sheet and preview. The choice shows at once and is remembered.
/// </summary>
public sealed partial class AddedNamesStyleViewModel(GetPreferences getPreferences, SetNamesAsWritten setNamesAsWritten, ILogger<AddedNamesStyleViewModel> logger)
    : PageViewModel(logger)
{
    private bool _picked;
    private bool _loading;

    /// <summary>Gets or sets a value indicating whether names show as the mod's files write them.</summary>
    [ObservableProperty]
    public partial bool AsWritten { get; set; }

    /// <summary>Gets the last pick's save.</summary>
    public Task Saving { get; private set; } = Task.CompletedTask;

    /// <summary>Reads the choice, once at the start. A preferences file that can't be read shows them tidied.</summary>
    public Task LoadAsync(CancellationToken cancellationToken = default) =>
        GuardAsync(
            async token =>
            {
                var read = await Task.Run(() => getPreferences.ExecuteAsync(new GetPreferencesRequest(), token), token);
                if (!_picked && read.TryGetValue(out var preferences, out _))
                {
                    _loading = true; // What was read isn't a pick, so it isn't saved again.
                    AsWritten = preferences.NamesAsWritten; // A pick made meanwhile stands.
                    _loading = false;
                }
            },
            cancellationToken);

    partial void OnAsWrittenChanged(bool value)
    {
        if (!_loading)
        {
            _picked = true;
            Saving = SaveAsync(Saving);
        }
    }

    // Each save waits for the one before and saves the latest pick, so quick picks keep the last one.
    private Task SaveAsync(Task before) =>
        GuardAsync(
            async token =>
            {
                await before;
                var saved = await Task.Run(() => setNamesAsWritten.ExecuteAsync(AsWritten, token), token); // Off the window's thread (ADR-0061).
                if (saved.Error is { } error)
                {
                    ReportError(error);
                    return;
                }

                ReportStatus(string.Empty); // An earlier pick's error is over.
            },
            CancellationToken.None);
}
