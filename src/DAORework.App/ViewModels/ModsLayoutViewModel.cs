using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Preferences;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>List | Cards</i> on Mods (ADR-0050 §5): the same mods as rows or as picture cards, with the same search, sort and
/// filters. The choice is remembered. Ticking several mods is in <i>List</i> only.
/// </summary>
public sealed partial class ModsLayoutViewModel(GetPreferences getPreferences, SetModsAsCards setModsAsCards, ILogger<ModsLayoutViewModel> logger)
    : PageViewModel(logger)
{
    private Task _saving = Task.CompletedTask;
    private bool _picked;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AsList))]
    public partial bool AsCards { get; private set; }

    public bool AsList => !AsCards;

    /// <summary>Reads the choice, once at the start. A preferences file that can't be read shows rows.</summary>
    public Task LoadAsync(CancellationToken cancellationToken = default) =>
        GuardAsync(
            async token =>
            {
                var read = await Task.Run(() => getPreferences.ExecuteAsync(new GetPreferencesRequest(), token), token);
                if (!_picked)
                {
                    AsCards = read.TryGetValue(out var preferences, out _) && preferences.ModsAsCards; // A pick made meanwhile stands.
                }
            },
            cancellationToken);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ShowCardsAsync(CancellationToken cancellationToken) => PickAsync(asCards: true, cancellationToken);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ShowListAsync(CancellationToken cancellationToken) => PickAsync(asCards: false, cancellationToken);

    // Shown at once. Each save waits for the one before and saves the latest pick, so quick clicks keep the last one.
    private Task PickAsync(bool asCards, CancellationToken cancellationToken)
    {
        (AsCards, _picked) = (asCards, true);
        var before = _saving;
        return _saving = GuardAsync(
            async token =>
            {
                await before;
                var saved = await Task.Run(() => setModsAsCards.ExecuteAsync(AsCards, token), token); // Off the window's thread (ADR-0061).
                if (saved.Error is { } error)
                {
                    ReportError(error);
                }
            },
            cancellationToken);
    }
}
