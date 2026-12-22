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
/// otherwise. <i>Make your own</i> asks for a name on a sheet (<see cref="Naming"/>), then makes it from the look that's
/// on: one sheet and one look however often it's pressed meanwhile. <i>Delete it</i> asks on a sheet first. The look that's on follows the window, whoever changed it, so
/// switching profiles shows theirs.
/// </summary>
public sealed partial class LookListViewModel : PageViewModel
{
    private readonly LookTiles _lookTiles;
    private readonly CreateLook _createLook;
    private readonly DeleteLook _deleteLook;
    private readonly ThemePreference _themes;
    private readonly Dictionary<string, int> _repictures = new(StringComparer.Ordinal);
    private readonly HashSet<string> _unread = new(StringComparer.Ordinal);

    private Look? _deleting;
    private Task? _making;

    public LookListViewModel(LookTiles lookTiles, CreateLook createLook, DeleteLook deleteLook, ThemePreference themes, ILogger<LookListViewModel> logger)
        : base(logger)
    {
        _lookTiles = lookTiles;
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

    /// <summary>Gets the sheet that asks a new look's name.</summary>
    public NewLookViewModel Naming { get; } = new();

    /// <summary>Gets the id of the look that's on: a theme's, or one of the player's own.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WornLook), nameof(WearsOwnLook))]
    public partial string? WornId { get; private set; }

    /// <summary>Gets what the sheet asks before a look is deleted, or null while it asks nothing.</summary>
    [ObservableProperty]
    public partial ChangeQuestion? Question { get; private set; }

    /// <summary>Gets the picture the latest <see cref="Repicture"/> started reading, so a test can wait for it.</summary>
    public Task Repictured { get; private set; } = Task.CompletedTask;

    /// <summary>Gets or sets the selected profile's own look, which a tile changes while the profile has one.</summary>
    public ProfileLookViewModel? ForProfile { get; set; }

    /// <summary>Gets the player's own look that's on, or null while one of the four is.</summary>
    public Look? WornLook => Tiles.FirstOrDefault(tile => tile.Id == WornId)?.Own;

    public bool WearsOwnLook => WornLook is not null;

    public Task LoadAsync(CancellationToken cancellationToken = default) =>
        GuardAsync(
            async token =>
            {
                var (tiles, unreadable) = await _lookTiles.ListAsync(token);
                var old = Tiles.ToList();
                Tiles.Clear();
                foreach (var tile in tiles)
                {
                    Tiles.Add(tile);
                }

                old.ForEach(tile => Free(tile.Picture));

                WornId = null; // The tiles are new, so the editor is told which look is on even if its id is the same.
                Follow();
                if (unreadable.Count > 0)
                {
                    ReportError(unreadable[0]);
                }
            },
            cancellationToken);

    /// <summary>Puts a saved look back in its tile, so the tile shows its new name, with the picture it has.</summary>
    public void Replace(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (Tiles.FirstOrDefault(tile => tile.Id == look.Id) is { } old)
        {
            Put(LookTile.Of(look, old.Picture));
        }
    }

    /// <summary>
    /// Blends a look's tile again as the window now blends it. Its picture is read again only when it's new
    /// (<paramref name="newPicture"/>) or its colours or tint changed; a moved slider keeps the pixels it has.
    /// </summary>
    public void Repicture(Look look, bool newPicture = false)
    {
        ArgumentNullException.ThrowIfNull(look);
        Repictured = GuardAsync(token => RepictureAsync(look, newPicture, token), CancellationToken.None);
    }

    partial void OnWornIdChanged(string? value) => WornChanged?.Invoke(this, WornLook);

    [RelayCommand]
    private Task PickAsync(LookTile tile, CancellationToken cancellationToken) =>
        GuardAsync(token => WearAsync(tile, token), cancellationToken);

    // One press asks once and makes one look: a press while the sheet asks or the look is made, from wherever (the button
    // is off meanwhile, but a key or another caller can still reach the command), is given what's already under way, so
    // the button stays off too. It takes no token: the toolkit cancels a running command's token each time it's started
    // again, which would cut the look being made short.
    [RelayCommand]
    private Task MakeYourOwnAsync() =>
        _making is { IsCompleted: false } making ? making : _making = AskThenMakeAsync();

    private async Task AskThenMakeAsync()
    {
        if (await Naming.AskAsync(FreeName(), [.. Tiles.Select(tile => tile.Name)]) is { } name)
        {
            await GuardAsync(token => MakeAsync(name, token), CancellationToken.None);
        }
    }

    private async Task MakeAsync(string name, CancellationToken token)
    {
        var from = WornLook?.BaseTheme ?? _themes.Current.Id; // Read here, on the window's thread.
        var request = new CreateLookRequest(name, from);
        if (!(await Task.Run(() => _createLook.ExecuteAsync(request, token), token)).TryGetValue(out var look, out var error))
        {
            ReportError(error);
            return;
        }

        var tile = LookTile.Of(look);
        Tiles.Add(tile);
        ListChanged?.Invoke(this, EventArgs.Empty);
        await WearAsync(tile, token);
    }

    // Asks first, on a sheet (ADR-0066 §4), about the look that's on now: the sheet keeps that one whatever happens next.
    [RelayCommand]
    private void Delete()
    {
        if (WornLook is not { } look)
        {
            return;
        }

        _deleting = look;
        Question = new ChangeQuestion(
            $"Delete {look.Name}?",
            look.Background is null
                ? "Profiles that wore it look the same as the rest."
                : "Profiles that wore it look the same as the rest. Your own picture files aren't touched.",
            "Delete it",
            "Keep it",
            ConfirmDeleteCommand);
    }

    [RelayCommand]
    private void KeepIt()
    {
        Question = null;
        _deleting = null;
    }

    [RelayCommand]
    private Task ConfirmDeleteAsync(CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                Question = null;
                if (_deleting is not { } look)
                {
                    return;
                }

                _deleting = null;
                if (!(await Task.Run(() => _deleteLook.ExecuteAsync(new DeleteLookRequest(look.Id), token), token)).TryGetValue(out var preferences, out var error))
                {
                    ReportError(error);
                    return;
                }

                var gone = Tiles.Single(tile => tile.Id == look.Id);
                Tiles.Remove(gone);
                Free(gone.Picture);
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

    private void Put(LookTile tile)
    {
        var index = Tiles.ToList().FindIndex(each => each.Id == tile.Id);
        if (index < 0)
        {
            return; // Deleted meanwhile.
        }

        var old = Tiles[index];
        Tiles[index] = tile;
        Free(old.Picture);

        OnPropertyChanged(nameof(WornLook));
        ListChanged?.Invoke(this, EventArgs.Empty);
    }

    // The window lets go of a tile's picture as another replaces it, so it's freed now rather than when collected, as a
    // mod page's pictures are; but not while a tile still shows its pixels, as one does after a slider moves.
    private void Free(LookTilePicture? picture)
    {
        if (picture is not null && !Tiles.Any(tile => ReferenceEquals(tile.Picture?.Image, picture.Image)))
        {
            picture.Dispose();
        }
    }

    // Only each look's latest picture is put in: one read a moment before it can finish after it. Looks count apart, so
    // reading one look's picture never drops another's.
    private async Task RepictureAsync(Look look, bool newPicture, CancellationToken token)
    {
        var mine = _repictures[look.Id] = _repictures.GetValueOrDefault(look.Id) + 1;
        if (newPicture)
        {
            _unread.Add(look.Id); // Until it's in, a slider moved meanwhile reads it too, not the old one's pixels.
        }

        var shown = _unread.Contains(look.Id) ? null : Tiles.FirstOrDefault(tile => tile.Id == look.Id)?.Picture;
        var picture = await _lookTiles.PictureOfAsync(look, shown, token);
        if (mine == _repictures[look.Id] && Tiles.FirstOrDefault(tile => tile.Id == look.Id) is { } now)
        {
            _unread.Remove(look.Id);
            Put(now with { Picture = picture });
        }
        else
        {
            Free(picture); // A later one is coming, or the look is gone.
        }
    }

    private string FreeName()
    {
        var taken = Tiles.Select(tile => tile.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Enumerable.Range(1, Tiles.Count + 1).Select(n => n == 1 ? "My look" : $"My look {n}").First(name => !taken.Contains(name));
    }
}
