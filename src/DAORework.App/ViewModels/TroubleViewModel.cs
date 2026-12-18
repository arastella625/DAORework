using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>When something goes wrong</i> on Fixes (ADR-0066 §3, M4): <i>Find the problem mod</i>, started from its own sheet,
/// with every mod it tests as its picture, and what's new since the game last worked. Both stay the Mods page's, which
/// reads its lists again after either changes your mods; this only shows them.
/// </summary>
public sealed partial class TroubleViewModel : ObservableObject
{
    private readonly ObservableCollection<LibraryModRow> _mods;

    public TroubleViewModel(ProblemSearchViewModel search, LastGameViewModel lastGame, ObservableCollection<LibraryModRow> mods)
    {
        ArgumentNullException.ThrowIfNull(search);
        ArgumentNullException.ThrowIfNull(mods);
        Search = search;
        LastGame = lastGame;
        _mods = mods;
        search.PropertyChanged += SearchChanged;
        mods.CollectionChanged += ModsChanged;
        ShowSuspects();
    }

    public ProblemSearchViewModel Search { get; }

    public LastGameViewModel LastGame { get; }

    /// <summary>Gets every mod the search tests, in the player's order.</summary>
    public ObservableCollection<SuspectRow> Suspects { get; } = [];

    /// <summary>Gets or sets a value indicating whether the sheet that starts a search is open.</summary>
    [ObservableProperty]
    public partial bool IsAsking { get; set; }

    /// <summary>Gets or sets a value indicating whether every mod goes off first, to learn whether it's a mod at all.</summary>
    [ObservableProperty]
    public partial bool PlainFirst { get; set; }

    /// <summary>Gets the mod the search came down to, for its picture.</summary>
    [ObservableProperty]
    public partial LibraryModRow? Culprit { get; private set; }

    [ObservableProperty]
    public partial string? StillOn { get; private set; }

    [ObservableProperty]
    public partial string? OffNow { get; private set; }

    [ObservableProperty]
    public partial string? RuledOut { get; private set; }

    /// <summary>Gets what saying it still happens tells the search, under that answer.</summary>
    [ObservableProperty]
    public partial string? StillMeans { get; private set; }

    /// <summary>Gets what saying it's gone tells the search, under that answer.</summary>
    [ObservableProperty]
    public partial string? GoneMeans { get; private set; }

    /// <summary>Opens the sheet, unless a search is under way: Fixes shows that one.</summary>
    [RelayCommand]
    private void Ask()
    {
        if (Search.IsIdle)
        {
            PlainFirst = false;
            IsAsking = true;
        }
    }

    [RelayCommand]
    private void CancelAsk() => IsAsking = false;

    /// <summary>The first round's preview opens in the window's middle, as every round's does.</summary>
    [RelayCommand]
    private Task StartAsync()
    {
        IsAsking = false;
        return PlainFirst ? Search.StartPlainCommand.ExecuteAsync(null) : Search.StartCommand.ExecuteAsync(null);
    }

    private void SearchChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ProblemSearchViewModel.Search))
        {
            ShowSuspects();
        }
    }

    // The rows are read again after each change, and a picture may come later.
    private void ModsChanged(object? sender, NotifyCollectionChangedEventArgs e) => ShowSuspects();

    private void ShowSuspects()
    {
        Suspects.Clear();
        var search = Search.Search;
        Culprit = search?.Culprit is { } culprit ? RowOf(culprit) : null;
        (StillMeans, GoneMeans) = (ProblemSearchWords.StillHappensMeans(search), ProblemSearchWords.ItsGoneMeans(search));
        if (search is null)
        {
            (StillOn, OffNow, RuledOut) = (null, null, null);
            return;
        }

        var ids = StringComparer.OrdinalIgnoreCase;
        var tested = search.Tested();
        SuspectState StateOf(string id) =>
            search.Off.Contains(id, ids) ? SuspectState.Off : search.Suspects.Contains(id, ids) ? SuspectState.On : SuspectState.Cleared;
        foreach (var id in tested)
        {
            if (RowOf(id) is { } row)
            {
                Suspects.Add(new SuspectRow(row, StateOf(id)));
            }
        }

        string Count(SuspectState state) => $"{tested.Count(id => StateOf(id) == state)} {SuspectRow.Words(state)}";
        (StillOn, OffNow, RuledOut) = (Count(SuspectState.On), Count(SuspectState.Off), Count(SuspectState.Cleared));
    }

    private LibraryModRow? RowOf(string id) => _mods.FirstOrDefault(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase));
}
