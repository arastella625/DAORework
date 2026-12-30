using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DAORework.App.ViewModels;

/// <summary>
/// The downloads <i>Add mods</i> lists as cards (ADR-0072 §4, M8): <i>New downloads</i>' own, so nothing is read that
/// it doesn't read, the first few of them. Pressing one, or dragging it onto the bookcase, adds it as a file dropped
/// there is, looked at first; one that got in, or that the player answered for, isn't offered again.
/// </summary>
public sealed partial class GuideDownloadsViewModel : ObservableObject
{
    /// <summary>How many cards fit beside the bookcase in the smallest window; <i>Add mods</i> offers every download.</summary>
    public const int Shows = 4;

    private NewDownloadsViewModel? _downloads;
    private GuideShelfViewModel? _shelf;

    /// <summary>Gets the cards, in <i>New downloads</i>' order.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Any))]
    public partial IReadOnlyList<NewDownloadRow> Cards { get; private set; } = [];

    public bool Any => Cards.Count > 0;

    /// <summary>Gets what the button to the rest says, or null when every download has its card.</summary>
    [ObservableProperty]
    public partial string? More { get; private set; }

    /// <summary>Follows the downloads, whose rows go as each is dealt with, and adds through the bookcase.</summary>
    public void Watch(NewDownloadsViewModel downloads, GuideShelfViewModel shelf)
    {
        ArgumentNullException.ThrowIfNull(downloads);
        (_downloads, _shelf) = (downloads, shelf);
        downloads.Rows.CollectionChanged += (_, _) => Fill();
        Fill();
    }

    [RelayCommand]
    private async Task AddAsync(NewDownloadRow card, CancellationToken cancellationToken)
    {
        if (_downloads is not { } downloads || _shelf is not { } shelf)
        {
            return;
        }

        var path = card.Download.File.Path;
        if ((await shelf.DropAsync([path], cancellationToken)).Count == 0)
        {
            await downloads.AnsweredAsync([path], cancellationToken); // One held back is let go once it's answered (#189).
        }
    }

    private void Fill()
    {
        var rows = _downloads?.Rows ?? [];
        Cards = [.. rows.Take(Shows)];
        More = rows.Count > Shows ? $"All {rows.Count} downloads" : null;
    }
}
