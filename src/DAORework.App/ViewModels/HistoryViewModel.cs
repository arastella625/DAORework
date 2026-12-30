using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DAORework.App.ViewModels;

/// <summary>
/// History (ADR-0066 §5, M6): every change to mods, fixes and saves in one list, newest first and grouped by day. While
/// it holds more than one kind, each row says which tab it's from and <i>Show</i> keeps to one, counted. Each kind still
/// undoes on its own, through its tab's changes, which ask on their sheet. Pointing at <i>Undo to here</i> lights every
/// change that goes with it, and once it's confirmed their bars lift off one after another before it's undone. Its top is Home's <i>Last change</i> (<see cref="ChangeTimeline"/>).
/// </summary>
public sealed partial class HistoryViewModel : ObservableObject
{
    private readonly TimeProvider _clock;
    private readonly IReadOnlyList<HistoryShowChoice> _choices = HistoryShowChoice.Each();
    private RecoverableChangesViewModel? _mods;
    private RecoverableChangesViewModel? _fixes;
    private SavesHistoryViewModel? _saves;
    private List<HistoryRow> _rows = [];
    private bool _stale;
    private PageViewModel? _saidBy; // Whose words Message has: another tab's fading leaves them.

    public HistoryViewModel(TimeProvider clock)
    {
        _clock = clock;
        Show = _choices[0];
        Offer();
    }

    /// <summary>Gets the lines of <i>Show</i>: <i>Everything</i> first, then each kind there is a change of.</summary>
    public ObservableCollection<HistoryShowChoice> ShowChoices { get; } = [];

    /// <summary>Gets the changes shown, by day, newest first.</summary>
    public ObservableCollection<HistoryDay> Days { get; } = [];

    /// <summary>Gets or sets which changes are shown.</summary>
    [ObservableProperty]
    public partial HistoryShowChoice Show { get; set; }

    /// <summary>Gets a value indicating whether there is any change at all, of any kind.</summary>
    [ObservableProperty]
    public partial bool HasChanges { get; private set; }

    /// <summary>Gets a value indicating whether there are changes of more than one kind, so <i>Show</i> can keep to one.</summary>
    [ObservableProperty]
    public partial bool HasKinds { get; private set; }

    /// <summary>Gets what was just undone, or what went wrong.</summary>
    [ObservableProperty]
    public partial string? Message { get; private set; }

    [ObservableProperty]
    public partial bool IsError { get; private set; }

    /// <summary>Gets the changes whose last one stopped part way, with their two ways out, or null. Nothing is undone until it's settled.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UndoCommand))]
    public partial RecoverableChangesViewModel? Stopped { get; private set; }

    /// <summary>Gets a value indicating whether putting saves back stopped part way. Saves has its ways out, and no saves are undone until one is taken.</summary>
    [ObservableProperty]
    public partial bool SavesStopped { get; private set; }

    /// <summary>Gets or sets how long after one bar starts to lift the next one does.</summary>
    public TimeSpan LiftGap { get; set; } = TimeSpan.FromMilliseconds(260);

    /// <summary>Gets or sets how long the last bar takes to lift: the door's <c>-undo</c> clip, 19 frames at 12 a second.</summary>
    public TimeSpan LiftTime { get; set; } = TimeSpan.FromSeconds(19 / 12d);

    /// <summary>Gets or sets whether the bars may be seen to lift, which the page knows: shown, with motion on, not in a plain look.</summary>
    public Func<bool>? MayLift { get; set; }

    /// <summary>Follows the Mods and Fixes tabs' changes, and the times saves were put back.</summary>
    public void Watch(RecoverableChangesViewModel mods, RecoverableChangesViewModel fixes, SavesHistoryViewModel saves)
    {
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(fixes);
        ArgumentNullException.ThrowIfNull(saves);
        (_mods, _fixes, _saves) = (mods, fixes, saves);
        foreach (var changes in new[] { mods, fixes })
        {
            changes.Backups.CollectionChanged += (_, _) => ReadWhenSettled(null);
            changes.Reread += (_, _) => ReadWhenSettled(changes);
            changes.PropertyChanged += Follow;
            changes.Undone += (_, e) => Say(changes, UndoWords.Done(e), isError: false);
            changes.BeforeUndoAsync = chain => LiftAsync(change => change is FilesChange files && files.Changes == changes && chain.Contains(files.Backup));
        }

        saves.Changes.CollectionChanged += (_, _) => ReadWhenSettled(null);
        saves.PropertyChanged += FollowSaves;
        saves.PutBack.PropertyChanged += FollowSaves;
        saves.PutBack.Undone += (_, said) => Say(saves.PutBack, said, isError: false);
        saves.PutBack.BeforeUndoAsync = backup => LiftAsync(change => change is SavesChange put && put.Row.Change.BeforeFile == backup);
        Read();
    }

    /// <summary>Reads the changes again, so each one's day and time are as of now: the page does when it's shown.</summary>
    public void Refresh() => ReadWhenSettled(null);

    /// <summary>Lights every change an undo back to before <paramref name="row"/>'s goes with, or none for null.</summary>
    public void Light(HistoryRow? row)
    {
        var chain = row is null ? [] : row.Change.Chain;
        foreach (var each in _rows)
        {
            each.IsLit = chain.Contains(each.Change);
        }
    }

    // Concurrent, so the button that asked keeps the keyboard's focus and the sheet can give it back.
    [RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanUndo))]
    private Task UndoAsync(HistoryRow row)
    {
        Light(null); // The sheet names them now.
        return row.Change.AskToUndoAsync();
    }

    private bool CanUndo(HistoryRow row) => Stopped is null;

    partial void OnShowChanged(HistoryShowChoice value) => Group();

    // A re-read clears a tab's list and adds each row, so History reads once every list is whole: when no tab is
    // busy, or when the one that undid says its own list is read, before the Library is.
    private void ReadWhenSettled(RecoverableChangesViewModel? whole)
    {
        if ((_mods != whole && _mods is { IsBusy: true }) || (_fixes != whole && _fixes is { IsBusy: true }) || _saves is { IsBusy: true })
        {
            _stale = true;
            return;
        }

        Read();
    }

    // The bars lift newest first, one after another, and then it's undone. Unseen, it's undone at once.
    private async Task LiftAsync(Func<HistoryChange, bool> goes)
    {
        Light(null);
        if (MayLift?.Invoke() != true)
        {
            return;
        }

        foreach (var row in _rows.Where(row => goes(row.Change)).ToList())
        {
            row.IsLifting = true;
            await Task.Delay(LiftGap, _clock);
        }

        await Task.Delay(LiftTime > LiftGap ? LiftTime - LiftGap : TimeSpan.Zero, _clock);
    }

    private void Follow(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not RecoverableChangesViewModel changes)
        {
            return;
        }

        switch (e.PropertyName)
        {
            case nameof(RecoverableChangesViewModel.ChangeUnfinished):
                Stopped = _mods is { ChangeUnfinished: true } ? _mods : _fixes is { ChangeUnfinished: true } ? _fixes : null;
                break;
            case nameof(RecoverableChangesViewModel.StatusMessage):
                Said(changes);
                break;
            case nameof(RecoverableChangesViewModel.IsBusy) when _stale:
                ReadWhenSettled(null);
                break;
        }
    }

    private void FollowSaves(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(SavesHistoryViewModel.IsUnfinished):
                SavesStopped = _saves is { IsUnfinished: true };
                break;
            case nameof(PageViewModel.StatusMessage) when sender is SavesPutBackViewModel putBack:
                Said(putBack);
                break;
            case nameof(PageViewModel.IsBusy) when _stale:
                ReadWhenSettled(null);
                break;
        }
    }

    // Its own success words count files, and a cancel says nothing was changed: History says what was undone instead.
    // Asking again clears its line, and so History's: what was said is about the last try. Anything said ends the undo,
    // so the bars go back: one that went wrong or was cancelled read nothing again, and after one that worked these are
    // new rows anyway.
    private void Said(PageViewModel changes)
    {
        if (!string.IsNullOrEmpty(changes.StatusMessage))
        {
            _rows.ForEach(row => row.IsLifting = false);
        }

        if (string.IsNullOrEmpty(changes.StatusMessage) ? changes == _saidBy : changes.IsError)
        {
            Say(changes, string.IsNullOrEmpty(changes.StatusMessage) ? null : changes.StatusMessage, changes.IsError);
        }
    }

    private void Say(PageViewModel by, string? message, bool isError) => (_saidBy, Message, IsError) = (by, message, isError);

    private void Read()
    {
        if (_mods is not { } mods || _fixes is not { } fixes || _saves is not { } saves)
        {
            return;
        }

        _stale = false;
        var now = _clock.GetLocalNow();
        List<HistoryRow> rows = [.. ChangeTimeline.Of(mods, fixes, saves).Select(change => RowOf(change, now))];
        if (rows.Count == _rows.Count && rows.Zip(_rows).All(pair => pair.First.SameAs(pair.Second)))
        {
            return; // Nothing new, as when the Mods tab reads its changes once more after an undo: it's built once.
        }

        _rows = rows;
        foreach (var choice in _choices)
        {
            choice.Count(_rows.Count(row => choice.Shows(row.Kind)));
        }

        HasKinds = _rows.Select(row => row.Kind).Distinct().Skip(1).Any();
        if (Show.Kind is not null && (!HasKinds || !_rows.Any(row => Show.Shows(row.Kind))))
        {
            // One kind is left, so Show is put away, or the kind it's on has none left: the list is built as it changes.
            Show = _choices[0];
        }
        else
        {
            Group();
        }

        Offer();
    }

    // As Show on Mods does, once Show is on none that goes: changed in place, or the box would forget what it's on.
    private void Offer()
    {
        foreach (var choice in _choices)
        {
            if (choice.Kind is { } kind && !_rows.Any(row => row.Kind == kind))
            {
                ShowChoices.Remove(choice);
            }
            else if (!ShowChoices.Contains(choice))
            {
                ShowChoices.Insert(ShowChoices.Count(c => c.Kind is null || c.Kind < choice.Kind), choice);
            }
        }
    }

    private HistoryRow RowOf(HistoryChange change, DateTimeOffset now)
    {
        var at = TimeZoneInfo.ConvertTime(change.At, _clock.LocalTimeZone);
        return new HistoryRow(change, (HistoryWhen.Day(at, now), HistoryWhen.Time(at, now)));
    }

    private void Group()
    {
        Days.Clear();
        foreach (var day in _rows.Where(row => Show.Shows(row.Kind)).GroupBy(row => row.Day))
        {
            var rows = day.ToList();
            rows.ForEach(row => (row.StartsDay, row.EndsDay, row.NamesKind) = (row == rows[0], row == rows[^1], HasKinds && Show.Kind is null));
            Days.Add(new HistoryDay(day.Key, rows));
        }

        HasChanges = _rows.Count > 0;
    }
}
