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
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AsList))]
    public partial bool AsCards { get; private set; }

    public bool AsList => !AsCards;

    /// <summary>Reads the choice. A preferences file that can't be read shows rows.</summary>
    public Task LoadAsync(CancellationToken cancellationToken = default) =>
        GuardAsync(
            async token => AsCards = (await Task.Run(() => getPreferences.ExecuteAsync(new GetPreferencesRequest(), token), token)).TryGetValue(out var preferences, out _) && preferences.ModsAsCards,
            cancellationToken);

    [RelayCommand]
    private Task ShowCardsAsync(CancellationToken cancellationToken) => ShowAsync(asCards: true, cancellationToken);

    [RelayCommand]
    private Task ShowListAsync(CancellationToken cancellationToken) => ShowAsync(asCards: false, cancellationToken);

    // Shown at once; saving it can't fail in a way the player needs to hear about before the next start.
    private Task ShowAsync(bool asCards, CancellationToken cancellationToken)
    {
        AsCards = asCards;
        return GuardAsync(token => Task.Run(() => setModsAsCards.ExecuteAsync(asCards, token), token), cancellationToken); // Off the window's thread (ADR-0061).
    }
}
