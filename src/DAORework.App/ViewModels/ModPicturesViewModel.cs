using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Abstractions;
using DAORework.Core.Common;

namespace DAORework.App.ViewModels;

/// <summary>
/// The pictures on <i>About this mod</i> (ADR-0049, P2.10-04): small copies of the pictures a mod came with or the player
/// added, the lead one large and, when there are more, each of them small beneath it to pick the lead from. A picture that
/// won't decode is left out and named under <i>Details</i>, never on the row.
/// </summary>
public sealed partial class ModPicturesViewModel : ObservableObject
{
    /// <summary>The most a page shows, so a mod with a folder of screenshots still opens quickly.</summary>
    public const int MaxShown = 9;

    private int _showing;

    /// <summary>Gets or sets where the small copies come from, set by the Mods tab.</summary>
    public IModThumbnails? Thumbnails { get; set; }

    /// <summary>Gets the lead picture, which stands where the crest would, or null when the mod has none that reads.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPicture))]
    public partial Bitmap? Lead { get; private set; }

    /// <summary>Gets every picture shown, the lead one first, small, when there is more than one to pick from.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMore))]
    public partial IReadOnlyList<ModPictureThumb> More { get; private set; } = [];

    /// <summary>Gets which pictures couldn't be shown, for <i>Details</i>, or null.</summary>
    [ObservableProperty]
    public partial string? Unreadable { get; private set; }

    public bool HasPicture => Lead is not null;

    public bool HasMore => More.Count > 0;

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ShowAsync(LibraryModRow? mod, CancellationToken cancellationToken)
    {
        var showing = ++_showing;
        Show(string.Empty, null, null, null);
        if (mod is null || Thumbnails is null)
        {
            return;
        }

        var shown = new List<(string Path, Bitmap Picture)>();
        var unreadable = new List<string>();
        foreach (var picture in mod.Pictures.Take(MaxShown))
        {
            Result<byte[]> thumbnail;
            try
            {
                thumbnail = await Thumbnails.ReadAsync(mod.Id, picture, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                Dispose(shown.Select(s => s.Picture)); // Another mod's page opened, which cancels this one.
                return;
            }

            if (showing != _showing)
            {
                Dispose(shown.Select(s => s.Picture)); // Another mod's page opened meanwhile.
                return;
            }

            if (thumbnail.TryGetValue(out var png, out _))
            {
                using var stream = new MemoryStream(png);
                shown.Add((picture, new Bitmap(stream)));
            }
            else
            {
                unreadable.Add(Path.GetFileName(picture));
            }
        }

        Show(mod.Id, mod.Pictures.Count > 0 ? mod.Pictures[0] : null, shown, unreadable.Count == 0 ? null : $"{Counted.Of(unreadable.Count, "picture")} couldn't be shown: {string.Join(", ", unreadable)}.");
    }

    private static void Dispose(IEnumerable<Bitmap> bitmaps)
    {
        foreach (var bitmap in bitmaps)
        {
            bitmap.Dispose();
        }
    }

    // The window lets go of the old pictures as these replace them, so they can be freed now rather than when collected.
    // The ring goes on the picture mod.json leads with: when that one won't read, none is ringed, and any can be picked.
    private void Show(string modId, string? lead, List<(string Path, Bitmap Picture)>? shown, string? unreadable)
    {
        List<Bitmap> old = Lead is null ? [] : [Lead, .. More.Skip(1).Select(t => t.Picture)];
        IReadOnlyList<ModPictureThumb> thumbs = shown is { Count: > 1 }
            ? [.. shown.Select((s, i) => new ModPictureThumb(modId, s.Path, s.Picture, i + 1, string.Equals(s.Path, lead, StringComparison.OrdinalIgnoreCase)))]
            : [];
        (Lead, More, Unreadable) = (shown is { Count: > 0 } ? shown[0].Picture : null, thumbs, unreadable);
        Dispose(old);
    }
}
