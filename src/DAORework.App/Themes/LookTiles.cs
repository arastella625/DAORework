using Avalonia.Media;
using Avalonia.Media.Immutable;
using DAORework.App.ViewModels;
using DAORework.Application.Looks;
using DAORework.Core.Common;
using DAORework.Core.Looks;
using Microsoft.Extensions.Logging;

namespace DAORework.App.Themes;

/// <summary>
/// The tiles Settings › <i>Look</i> shows (MOCK-PASSES M7): the four, then the player's own, each of those by its own
/// picture once it has one, blended as the window blends it (<see cref="LookPictureBlend"/>). A picture that can't be
/// read leaves its tile on its start look's backdrop, with a warning in the log, as the window does
/// (<see cref="LookPresenter"/>).
/// </summary>
public sealed class LookTiles
{
    /// <summary>The width a tile's picture is drawn at: twice the widest tile, so it stays sharp on a 2x screen.</summary>
    public const int PictureWidth = 480;

    private readonly ListLooks _listLooks;
    private readonly LoadLook _loadLook;
    private readonly ThemeSwitcher _switcher;
    private readonly ILogger<LookTiles> _logger;

    public LookTiles(ListLooks listLooks, LoadLook loadLook, ThemeSwitcher switcher, ILogger<LookTiles> logger)
    {
        _listLooks = listLooks;
        _loadLook = loadLook;
        _switcher = switcher;
        _logger = logger;
    }

    /// <returns>Every tile, and the looks that couldn't be read, which have none.</returns>
    public async Task<(IReadOnlyList<LookTile> Tiles, IReadOnlyList<Error> Unreadable)> ListAsync(CancellationToken cancellationToken = default)
    {
        var listing = (await Task.Run(() => _listLooks.ExecuteAsync(new ListLooksRequest(), cancellationToken), cancellationToken)).Value; // Listing never fails: bad looks are reported in it.
        var own = new List<LookTile>();
        foreach (var look in listing.Looks)
        {
            own.Add(LookTile.Of(look, await PictureOfAsync(look, cancellationToken: cancellationToken)));
        }

        return ([.. AppThemes.All.Select(LookTile.Of), .. own], listing.Unreadable);
    }

    /// <param name="look">The look, as it's kept now.</param>
    /// <param name="shown">The picture its tile shows, whose pixels are kept when only the fit, blur or veil moved;
    /// null to read the picture whatever changed, as when the picture itself is new.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns><paramref name="look"/>'s picture as its tile shows it, or null while it has none or it can't be read.</returns>
    public async Task<LookTilePicture?> PictureOfAsync(Look look, LookTilePicture? shown = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (look.Background is not { } background)
        {
            return null;
        }

        // The look's colours are read here, on the window's thread, as the window reads them; the picture is drawn apart.
        var colours = LookAppearance.Build(_switcher.DictionaryOf(AppThemes.Find(look.BaseTheme) ?? AppThemes.Default), look).Dictionary;
        var blend = LookPictureBlend.Of(background, colours);
        if (shown?.Blend is { } was && was.SamePixels(blend))
        {
            return was == blend ? shown : new LookTilePicture(blend.Over(shown.Image), shown.Ground) { Blend = blend }; // No read: a slider moved.
        }

        var ground = new ImmutableSolidColorBrush(Color.FromRgb(blend.Background.R, blend.Background.G, blend.Background.B));
        return await Task.Run(
            async () =>
            {
                if (!(await _loadLook.ExecuteAsync(new LoadLookRequest(look.Id), cancellationToken)).TryGetValue(out var loaded, out var error))
                {
                    _logger.LogWarning("The look {Look}'s tile shows its backdrop: {Code} {Message}", look.Id, error.Code, error.Message);
                    return null;
                }

                return Render(look.Id, loaded, blend) is { } layer ? new LookTilePicture(layer, ground) { Blend = blend } : null;
            },
            cancellationToken);
    }

    private LookPictureLayer? Render(string lookId, LoadedLook loaded, LookPictureBlend blend)
    {
        if (loaded.Picture is not { } bytes)
        {
            if (loaded.PictureError is { } error)
            {
                _logger.LogWarning("The look {Look}'s tile shows its backdrop: {Code} {Message}", lookId, error.Code, error.Message);
            }

            return null;
        }

        try
        {
            return blend.Render(bytes, PictureWidth);
        }
        catch (InvalidDataException exception)
        {
            // The copy was damaged after it was imported: the window shows the look without it too.
            _logger.LogWarning(exception, "The look {Look}'s tile shows its backdrop: its picture could not be decoded.", lookId);
            return null;
        }
    }
}
