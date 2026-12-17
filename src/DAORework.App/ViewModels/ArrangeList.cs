using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Core.Mods.Planning;

namespace DAORework.App.ViewModels;

/// <summary>
/// What <i>Arrange</i> lists (ADR-0066 §3): only the mods whose order changes a file, each with its picture, as the
/// rest can go in any order, and those a click away. A move here goes past the mod above or below it in this list,
/// whatever is hidden between them, so every press shows a change.
/// </summary>
public sealed partial class ArrangeList : ObservableObject
{
    private readonly IReadOnlyList<LibraryModRow> _mods;

    public ArrangeList(LoadOrderViewModel loadOrder, IReadOnlyList<LibraryModRow> mods)
    {
        ArgumentNullException.ThrowIfNull(loadOrder);
        LoadOrder = loadOrder;
        _mods = mods;
        loadOrder.Order.CollectionChanged += Follow;
        Rebuild();
    }

    /// <summary>Gets the whole order, its preview and the files its mods share.</summary>
    public LoadOrderViewModel LoadOrder { get; }

    /// <summary>Gets the mods <i>Arrange</i> lists, in order.</summary>
    public ObservableCollection<ArrangeRow> Shown { get; } = [];

    /// <summary>Gets or sets a value indicating whether the mods that share no file are listed too.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OthersLine), nameof(OthersLabel))]
    public partial bool ShowsAll { get; set; }

    /// <summary>Gets how many mods that are on share no file another one changes.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OthersLine), nameof(OthersLabel), nameof(HasOthers))]
    public partial int OthersCount { get; private set; }

    /// <summary>Gets a value indicating whether mods are on and none of them shares a file, which its own picture says.</summary>
    [ObservableProperty]
    public partial bool NoneShare { get; private set; }

    /// <summary>Gets a value indicating whether some mods are left out, or could be.</summary>
    public bool HasOthers => OthersCount > 0;

    /// <summary>Gets what is said of the mods that share no file.</summary>
    public string? OthersLine => (OthersCount, ShowsAll) switch
    {
        (0, _) => null,
        _ when NoneShare => "None of the mods that are on change the same file, so their order makes no difference.",
        (1, false) => "1 more mod is on. It changes no file another mod does, so its place makes no difference.",
        (var n, false) => $"{n} more mods are on. They change no file another mod does, so their places make no difference.",
        (1, true) => "1 of these changes no file another mod does, so its place makes no difference.",
        (var n, true) => $"{n} of these change no file another mod does, so their places make no difference.",
    };

    /// <summary>Gets the button that shows or hides them.</summary>
    public string OthersLabel => ShowsAll ? "Show only mods that share files" : OthersCount == 1 ? "Show it" : "Show them";

    /// <summary>The mods whose order changes what the game gets: each that ships a file another one does, with its own copy.</summary>
    public static IReadOnlySet<string> Sharing(ModActivationPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return plan.Conflicts.BetweenMods
            .Where(c => !c.SameContent)
            .SelectMany(c => c.OtherModIds.Append(c.Winner.ModId))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The place in the whole order a mod dropped into gap <paramref name="gap"/> of <see cref="Shown"/> lands (ADR-0038).
    /// Dropped beside itself it stays, rather than moving past a mod that isn't listed for no difference.
    /// </summary>
    public int PlaceFor(ArrangeRow row, int gap)
    {
        ArgumentNullException.ThrowIfNull(row);
        var from = row.Row.Position - 1;
        if (Shown.IndexOf(row) is var at && (gap == at || gap == at + 1))
        {
            return from;
        }

        return ArrangeDrop.Place(from, gap < Shown.Count ? Shown[gap].Row.Position - 1 : Shown[^1].Row.Position);
    }

    [RelayCommand]
    private void ToggleShowAll()
    {
        ShowsAll = !ShowsAll;
        Rebuild();
    }

    [RelayCommand]
    private Task MoveUpAsync(ArrangeRow row) =>
        Shown.IndexOf(row) is > 0 and var at ? LoadOrder.MoveToPlaceAsync(row.Row, Shown[at - 1].Row.Position - 1) : Task.CompletedTask;

    [RelayCommand]
    private Task MoveDownAsync(ArrangeRow row) =>
        Shown.IndexOf(row) is >= 0 and var at && at < Shown.Count - 1 ? LoadOrder.MoveToPlaceAsync(row.Row, Shown[at + 1].Row.Position - 1) : Task.CompletedTask;

    [RelayCommand]
    private Task MoveToTopAsync(ArrangeRow row) => LoadOrder.MoveToPlaceAsync(row.Row, 0);

    [RelayCommand]
    private Task MoveToBottomAsync(ArrangeRow row) => LoadOrder.MoveToPlaceAsync(row.Row, LoadOrder.Order.Count - 1);

    // The order is filled again after every plan, cleared and then added a mod at a time.
    private void Follow(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add && e.NewItems is { } added)
        {
            foreach (var row in added.OfType<LoadOrderRow>().Where(r => ShowsAll || r.SharesFiles))
            {
                Shown.Add(new ArrangeRow(row, _mods.FirstOrDefault(m => string.Equals(m.Id, row.Id, StringComparison.OrdinalIgnoreCase))));
            }

            Count();
            return;
        }

        Rebuild();
    }

    private void Rebuild()
    {
        Shown.Clear();
        Follow(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, LoadOrder.Order.ToList()));
    }

    private void Count()
    {
        var sharing = LoadOrder.Order.Count(r => r.SharesFiles);
        NoneShare = LoadOrder.Order.Count > 0 && sharing == 0;
        OthersCount = LoadOrder.Order.Count - sharing;
        OnPropertyChanged(nameof(OthersLine));
    }
}
