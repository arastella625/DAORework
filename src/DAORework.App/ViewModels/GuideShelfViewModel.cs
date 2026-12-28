using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DAORework.App.ViewModels;

/// <summary>
/// The guide's bookcase (ADR-0072 §4): a book for each mod in the Library, and for <i>Turn them on</i> the first of them,
/// as many as fit the smallest window, each as its kind's crest with its switch, and the rest on Mods. Downloads dropped on it are added as on Mods, and <i>Add mods</i>
/// opens that sheet. A crest lifts once, as its mod is turned on.
/// </summary>
public sealed partial class GuideShelfViewModel : ObservableObject
{
    /// <summary>How many mods <i>Turn them on</i> shows: two rows of three, which fit the smallest window. The rest are on Mods.</summary>
    public const int Holds = 6;

    private IReadOnlyList<LibraryModRow> _watched = [];
    private RowList<LibraryModRow>? _mods;
    private HashSet<string> _off = [];
    private IReadOnlyList<(string Id, string Title, bool IsOn)> _shown = [];

    /// <summary>Gets the crests <i>Turn them on</i> shows, in the Library's order.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial IReadOnlyList<ShelfCrest> Crests { get; private set; } = [];

    /// <summary>Gets every mod's id, in the Library's order: each is a book, and the bookcase shows as many as it holds.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> Books { get; private set; } = [];

    public bool IsEmpty => Crests.Count == 0;

    /// <summary>Gets a value indicating whether the Library holds more than <i>Turn them on</i> shows, which <i>See them all on Mods</i> shows.</summary>
    [ObservableProperty]
    public partial bool HasMore { get; private set; }

    /// <summary>Gets what the bookcase says when a dropped file couldn't be added: Mods says why.</summary>
    [ObservableProperty]
    public partial string? Said { get; private set; }

    /// <summary>Gets or sets whether the last add failed, set by Home: the Library says so, on Mods.</summary>
    public Func<bool> AddFailed { get; set; } = () => false;

    /// <summary>Gets or sets how dropped files are added, set by Home: as on Mods, looked at first.</summary>
    public Func<IReadOnlyList<string>, CancellationToken, Task<IReadOnlyList<string>>>? AddPathsAsync { get; set; }

    /// <summary>Gets or sets what <i>Add mods</i> opens, set by Home: the <i>Add mods</i> sheet.</summary>
    public IAsyncRelayCommand? OpenAddMods { get; set; }

    /// <summary>Follows the Library, whose rows are replaced as it's read again.</summary>
    public void Watch(RowList<LibraryModRow> mods)
    {
        ArgumentNullException.ThrowIfNull(mods);
        _mods = mods;
        mods.CollectionChanged += (_, _) => Fill();
        Fill();
    }

    /// <summary>Adds the files dropped on the bookcase, and says so here when one couldn't be added.</summary>
    /// <returns>The paths that didn't get in: those that failed, and those held back until the player answers.</returns>
    public async Task<IReadOnlyList<string>> DropAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paths);
        Said = null;
        var left = await (AddPathsAsync?.Invoke(paths, cancellationToken) ?? Task.FromResult(paths));
        Said = (left.Count, AddFailed()) switch
        {
            (0, _) or (_, false) => null,
            (1, _) => "That file couldn't be added. Mods says why.",
            (var count, _) => $"{count} files couldn't be added. Mods says why.",
        };
        return left;
    }

    [RelayCommand]
    private Task AddModsAsync() => OpenAddMods?.ExecuteAsync(null) ?? Task.CompletedTask;

    // A switch moves once its change is applied, so the crest of the mod it turned on lifts then.
    private void OnRowChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(LibraryModRow.IsActive))
        {
            Fill();
        }
    }

    private void FillBooks()
    {
        IReadOnlyList<string> books = [.. (_mods ?? []).Select(row => row.Id)];
        if (!books.SequenceEqual(Books))
        {
            Books = books;
        }
    }

    // A mod that was off at the last fill and is on now lifts: the Library may have read its rows again meanwhile. The
    // crests stay as they are while the same mods are on the shelf with the same switches, so a lift plays out once.
    private void Fill()
    {
        foreach (var row in _watched)
        {
            row.PropertyChanged -= OnRowChanged;
        }

        _watched = [.. (_mods ?? []).Take(Holds)];
        HasMore = (_mods?.Count ?? 0) > Holds;
        FillBooks();
        foreach (var row in _watched)
        {
            row.PropertyChanged += OnRowChanged;
        }

        IReadOnlyList<ShelfCrest> crests = [.. _watched.Select(row => new ShelfCrest(row, row.IsActive && _off.Contains(row.Id)))];
        _off = [.. (_mods ?? []).Where(row => !row.IsActive).Select(row => row.Id)];
        IReadOnlyList<(string Id, string Title, bool IsOn)> shown = [.. crests.Select(crest => (crest.Row.Id, crest.Title, crest.IsOn))];
        if (!shown.SequenceEqual(_shown))
        {
            (Crests, _shown) = (crests, shown); // As shown: a crest's own row may have changed since.
        }
    }
}
