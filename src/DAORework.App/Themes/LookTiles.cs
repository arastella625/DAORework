using Avalonia.Media;
using Avalonia.Media.Imaging;
using DAORework.App.ViewModels;
using DAORework.Application.Looks;
using DAORework.Core.Common;
using DAORework.Core.Looks;
using Microsoft.Extensions.Logging;

namespace DAORework.App.Themes;

/// <summary>
/// The tiles Settings › <i>Look</i> shows (MOCK-PASSES M7): the four, then the player's own, each of those by its own
/// picture once it has one. A picture that can't be read leaves its tile on its start look's backdrop, with a warning
/// in the log, as the window does (<see cref="LookPresenter"/>).
/// </summary>
public sealed class LookTiles
{
    /// <summary>The width a tile's picture is decoded to: twice the widest tile, so it stays sharp on a 2x screen.</summary>
    public const int PictureWidth = 480;

    private readonly ListLooks _listLooks;
    private readonly LoadLook _loadLook;
    private readonly ILogger<LookTiles> _logger;

    public LookTiles(ListLooks listLooks, LoadLook loadLook, ILogger<LookTiles> logger)
    {
        _listLooks = listLooks;
        _loadLook = loadLook;
        _logger = logger;
    }

    /// <returns>Every tile, and the looks that couldn't be read, which have none.</returns>
    public async Task<(IReadOnlyList<LookTile> Tiles, IReadOnlyList<Error> Unreadable)> ListAsync(CancellationToken cancellationToken = default)
    {
        var listing = (await Task.Run(() => _listLooks.ExecuteAsync(new ListLooksRequest(), cancellationToken), cancellationToken)).Value; // Listing never fails: bad looks are reported in it.
        var own = new List<LookTile>();
        foreach (var look in listing.Looks)
        {
            own.Add(LookTile.Of(look, await PictureOfAsync(look, cancellationToken)));
        }

        return ([.. AppThemes.All.Select(LookTile.Of), .. own], listing.Unreadable);
    }

    /// <returns><paramref name="look"/>'s picture as its tile shows it, or null while it has none or it can't be read.</returns>
    public async Task<IImage?> PictureOfAsync(Look look, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (look.Background is null)
        {
            return null;
        }

        return await Task.Run(
            async () =>
            {
                if (!(await _loadLook.ExecuteAsync(new LoadLookRequest(look.Id), cancellationToken)).TryGetValue(out var loaded, out var error))
                {
                    _logger.LogWarning("The look {Look}'s tile shows its backdrop: {Code} {Message}", look.Id, error.Code, error.Message);
                    return null;
                }

                return Decode(look.Id, loaded);
            },
            cancellationToken);
    }

    private Bitmap? Decode(string lookId, LoadedLook loaded)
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
            using var stream = new MemoryStream(bytes);
            return Bitmap.DecodeToWidth(stream, PictureWidth, BitmapInterpolationMode.HighQuality);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or NotSupportedException)
        {
            // The copy was damaged after it was imported: the window shows the look without it too.
            _logger.LogWarning(exception, "The look {Look}'s tile shows its backdrop: its picture could not be decoded.", lookId);
            return null;
        }
    }
}
