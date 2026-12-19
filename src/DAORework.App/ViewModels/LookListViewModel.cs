using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.App.Themes;
using DAORework.Application.Looks;
using DAORework.Core.Looks;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// Settings › <i>Look</i> (MOCK-PASSES M7, ADR-0017): the four looks and the player's own, each a tile. Pressing one
/// changes the window at once and keeps it: for the profile alone while it has a look of its own, for every profile
/// otherwise. <i>Make your own</i> starts from the look that's on. The look that's on follows the window, whoever
/// changed it, so switching profiles shows theirs.
/// </summary>
public sealed partial class LookListViewModel : PageViewModel
{
    private readonly ListLooks _listLooks;
    private readonly CreateLook _createLook;
    private readonly DeleteLook _deleteLook;
    private readonly ThemePreference _themes;

    public LookListViewModel(ListLooks listLooks, CreateLook createLook, DeleteLook deleteLook, ThemePreference themes, ILogger<LookListViewModel> logger)
        : base(logger)
    {
        _listLooks = listLooks;
        _createLook = createLook;
        _deleteLook = deleteLook;
        _themes = themes;
        themes.Shown += (_, _) => Follow();
    }

    /// <summary>Raised when the look that's on becomes another of the player's own, or none of them (null).</summary>
    public event EventHandler<Look?>? WornChanged;

    /// <summary>Raised after a look is made, saved or deleted, so what offers the looks can read them again.</summary>
    public event EventHandler? ListChanged;

    public ObservableCollection<LookTile> Tiles { get; } = [];

    /// <summary>Gets the id of the look that's on: a theme's, or one of the player's own.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WornLook), nameof(WearsOwnLook))]
    public partial string? WornId { get; private set; }

    /// <summary>Gets or sets whether <i>Delete it</i> was pressed once: the second press deletes.</summary>
    [ObservableProperty]
    public partial bool ConfirmingDelete { get; set; }

    /// <summary>Gets or sets the selected profile's own look, which a tile changes while the profile has one.</summary>
    public ProfileLookViewModel? ForProfile { get; set; }

    /// <summary>Gets the player's own look that's on, or null while one of the four is.</summary>
    public Look? WornLook => Tiles.FirstOrDefault(tile => tile.Id == WornId)?.Own;

    public bool WearsOwnLook => WornLook is not null;

    public Task LoadAsync(CancellationToken cancellationToken = default) =>
        GuardAsync(
            async token =>
            {
                var listing = (await Task.Run(() => _listLooks.ExecuteAsync(new ListLooksRequest(), token), token)).Value; // Listing never fails: bad looks are reported in it.
                Tiles.Clear();
                foreach (var tile in AppThemes.All.Select(LookTile.Of).Concat(listing.Looks.Select(LookTile.Of)))
                {
                    Tiles.Add(tile);
                }

                WornId = null; // The tiles are new, so the editor is told which look is on even if its id is the same.
                Follow();
                if (listing.Unreadable.Count > 0)
                {
                    ReportError(listing.Unreadable[0]);
                }
            },
            cancellationToken);

    /// <summary>Puts a saved look back in its tile, so the tile shows its new name.</summary>
    public void Replace(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        var index = Tiles.ToList().FindIndex(tile => tile.Id == look.Id);
        if (index >= 0)
        {
            Tiles[index] = LookTile.Of(look);
            OnPropertyChanged(nameof(WornLook));
            ListChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    partial void OnWornIdChanged(string? value)
    {
        ConfirmingDelete = false;
        WornChanged?.Invoke(this, WornLook);
    }

    [RelayCommand]
    private Task PickAsync(LookTile tile, CancellationToken cancellationToken) =>
        GuardAsync(token => WearAsync(tile, token), cancellationToken);

    [RelayCommand]
    private Task MakeYourOwnAsync(CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                var from = WornLook?.BaseTheme ?? _themes.Current.Id; // Read here, on the window's thread.
                var request = new CreateLookRequest(FreeName(), from);
                if (!(await Task.Run(() => _createLook.ExecuteAsync(request, token), token)).TryGetValue(out var look, out var error))
                {
                    ReportError(error);
                    return;
                }

                var tile = LookTile.Of(look);
                Tiles.Add(tile);
                ListChanged?.Invoke(this, EventArgs.Empty);
                await WearAsync(tile, token);
            },
            cancellationToken);

    [RelayCommand]
    private Task DeleteAsync(CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                if (WornLook is not { } look)
                {
                    return;
                }

                if (!ConfirmingDelete)
                {
                    ConfirmingDelete = true;
                    ReportStatus($"Press Delete it again to delete {look.Name} and its picture. Profiles that wore it look the same as the rest.");
                    return;
                }

                if (!(await Task.Run(() => _deleteLook.ExecuteAsync(new DeleteLookRequest(look.Id), token), token)).TryGetValue(out var preferences, out var error))
                {
                    ReportError(error);
                    return;
                }

                Tiles.Remove(Tiles.Single(tile => tile.Id == look.Id));
                ListChanged?.Invoke(this, EventArgs.Empty);
                await _themes.ShowAppWideAsync(preferences.Look, token);
                ReportSuccess($"Deleted {look.Name}.");
            },
            cancellationToken);

    // For the profile alone while it has a look of its own (ADR-0017), for every profile otherwise.
    private async Task WearAsync(LookTile tile, CancellationToken token)
    {
        if (ForProfile is { HasOwnLook: true } profile)
        {
            if (profile.Choices.All(choice => choice.Id != tile.Id))
            {
                await profile.RefreshAsync(token); // A look made a moment ago.
            }

            await profile.ChooseCommand.ExecuteAsync(profile.Choices.First(choice => choice.Id == tile.Id));
            Follow();
            return;
        }

        var kept = tile.Own is null ? await _themes.ChooseAsync(tile.Base, token) : await _themes.ChooseLookAsync(tile.Id, token);
        if (!kept.TryGetValue(out _, out var error))
        {
            ReportError(error);
        }

        Follow();
    }

    private void Follow() => WornId = _themes.CurrentLookId ?? _themes.Current.Id;

    private string FreeName()
    {
        var taken = Tiles.Select(tile => tile.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Enumerable.Range(1, Tiles.Count + 1).Select(n => n == 1 ? "My look" : $"My look {n}").First(name => !taken.Contains(name));
    }
}
