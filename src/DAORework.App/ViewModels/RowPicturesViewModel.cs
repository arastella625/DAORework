using Avalonia;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Abstractions;

namespace DAORework.App.ViewModels;

/// <summary>
/// The small picture on each mod's row (ADR-0050 §2) and card (§5): the lead picture the mod came with, read after the list is on
/// screen so it never waits for one. A row whose picture won't read keeps its crest; the mod's page says which it was.
/// </summary>
public sealed partial class RowPicturesViewModel : ObservableObject
{
    /// <summary>
    /// How long a copy's shorter edge is kept: a card's picture at 100% and 125%, and a row's at 200%. Each mod's copy
    /// stays in memory, about 140 KB of it at this size.
    /// </summary>
    public const int Edge = 160;

    private readonly HashSet<(string Mod, string Picture)> _unreadable = [];
    private int _filling;

    /// <summary>Gets or sets where the small copies come from, set by the Mods tab.</summary>
    public IModThumbnails? Thumbnails { get; set; }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task FillAsync(IReadOnlyList<LibraryModRow> rows)
    {
        var filling = ++_filling;
        if (Thumbnails is null)
        {
            return;
        }

        foreach (var row in rows.Where(r => r.Picture is null && r.Pictures.Count > 0 && !_unreadable.Contains((r.Id, r.Pictures[0]))))
        {
            var thumbnail = await Thumbnails.ReadAsync(row.Id, row.Pictures[0]);
            if (filling != _filling)
            {
                return; // The Library was read again, and its rows are being filled instead.
            }

            if (thumbnail.TryGetValue(out var png, out _))
            {
                row.Picture = Decode(png); // On the window's thread, as the page's are: a copy no bigger than 480 decodes at once.
            }
            else
            {
                _unreadable.Add((row.Id, row.Pictures[0])); // It can be up to 50 MB, so it isn't read again with each change.
            }
        }
    }

    private static Bitmap Decode(byte[] png)
    {
        using var stream = new MemoryStream(png);
        var picture = new Bitmap(stream);
        var size = picture.PixelSize;
        var scale = (double)Edge / Math.Min(size.Width, size.Height);
        if (scale >= 1)
        {
            return picture; // Small, or long and thin; scaling a thin one by its long edge would leave it no height.
        }

        using (picture)
        {
            return picture.CreateScaledBitmap(new PixelSize((int)(size.Width * scale), (int)(size.Height * scale)));
        }
    }
}
