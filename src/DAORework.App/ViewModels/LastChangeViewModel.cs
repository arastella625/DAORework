using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>Last change</i> on Home (ADR-0066 §2): the newest change to mods, fixes or saves, the mod it was about, and <i>Undo</i>,
/// which asks first. Once undone it says so, until a newer change is made. It asks the same way out of a change that stopped.
/// </summary>
public sealed partial class LastChangeViewModel : ObservableObject
{
    private ModsTabViewModel? _mods;
    private FixStatusViewModel? _fixes;
    private SavesHistoryViewModel? _saves;
    private HistoryChange? _last;
    private DateTimeOffset _undoneAt;
    private DateTimeOffset _askedAt;
    private bool _isLoading;

    /// <summary>Gets what it did, such as <i>Turned on Blue Hair</i>, or null when nothing has been changed yet.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOne))]
    public partial string? Text { get; private set; }

    [ObservableProperty]
    public partial DateTimeOffset? At { get; private set; }

    /// <summary>Gets why it has no <i>Undo</i>, or null.</summary>
    [ObservableProperty]
    public partial string? Note { get; private set; }

    /// <summary>Gets the mod it was about, whose picture or crest shows, or null when it was about more than one or a fix.</summary>
    [ObservableProperty]
    public partial LibraryModRow? Mod { get; private set; }

    /// <summary>Gets a value indicating whether it has just been undone.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OffersUndo))]
    public partial bool IsUndone { get; private set; }

    /// <summary>Gets a value indicating whether it can be undone: not one whose backup has gone, nor while putting saves back is unfinished.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OffersUndo))]
    public partial bool CanUndo { get; private set; }

    public bool OffersUndo => CanUndo && !IsUndone;

    /// <summary>Gets the changes Home asked something of, whose answer it shows as History does, or null.</summary>
    [ObservableProperty]
    public partial PageViewModel? Asked { get; private set; }

    /// <summary>Gets a value indicating whether a change stopped part way: the headline has its two ways out, so this waits.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOne))]
    public partial bool HasStopped { get; private set; }

    public bool HasOne => Text is not null && !HasStopped;

    /// <summary>Follows the Mods and Fixes tabs' changes, and the times saves were put back.</summary>
    public void Watch(ModsTabViewModel mods, FixStatusViewModel fixes, SavesHistoryViewModel saves)
    {
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(fixes);
        ArgumentNullException.ThrowIfNull(saves);
        (_mods, _fixes, _saves) = (mods, fixes, saves);
        NotifyCollectionChangedEventHandler changed = (_, _) => Show();
        mods.Changes.Backups.CollectionChanged += changed;
        fixes.Backups.CollectionChanged += changed;
        saves.Changes.CollectionChanged += changed;
        mods.Library.Mods.CollectionChanged += changed; // Its picture comes with its row.
        foreach (var changes in new RecoverableChangesViewModel[] { mods.Changes, fixes })
        {
            changes.Undone += (_, e) => ShowUndone(e.Change);
            changes.PropertyChanged += (_, _) => HasStopped = mods.Changes.ChangeUnfinished || fixes.ChangeUnfinished;
        }

        Show();
    }

    /// <summary>Shows nothing while another profile loads: until then the tabs still have the last one's changes, which it would undo.</summary>
    public void Forget()
    {
        _isLoading = true;
        (_last, IsUndone, Asked, Text, At, Mod, Note) = (null, false, null, null, null, null, null);
    }

    /// <summary>Shows the newest change there is, once the profile chosen has loaded.</summary>
    public void ShowLoaded()
    {
        _isLoading = false;
        Show();
    }

    /// <summary>Asks to finish the change that stopped, whether it was to mods or to fixes.</summary>
    public void AskToFinish()
    {
        Asking(Stopped());
        Stopped()?.AskToFinishCommand.Execute(null);
    }

    /// <summary>Asks to put back the change that stopped.</summary>
    public void AskToPutBack()
    {
        Asking(Stopped());
        Stopped()?.AskToPutBackCommand.Execute(null);
    }

    // The button stays usable while it asks, or it would lose the keyboard's focus and the sheet would have none to give back.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task UndoAsync()
    {
        if (_last is not { } last)
        {
            return Task.CompletedTask;
        }

        Asking(last.Where);
        return last.AskToUndoAsync();
    }

    private RecoverableChangesViewModel? Stopped() => _mods is { Changes.ChangeUnfinished: true } mods ? mods.Changes : _fixes;

    private void Asking(PageViewModel? changes)
    {
        _askedAt = _last?.At ?? DateTimeOffset.MinValue;
        Asked = changes;
    }

    // Told before the lists are read again, so the newest change is still the one before the undo.
    private void ShowUndone(string? change)
    {
        _undoneAt = _last?.At ?? DateTimeOffset.MinValue;
        (Text, At, Mod, Note, IsUndone) = ($"Undone: {change ?? "the change that stopped"}", null, null, null, true);
    }

    private void Show()
    {
        if (_isLoading || _mods is not { } mods || _fixes is not { } fixes || _saves is not { } saves)
        {
            return;
        }

        _last = ChangeTimeline.Of(mods.Changes, fixes, saves) is [var top, ..] ? top : null; // The top of History's list.
        if (!IsUndone || _last?.At > _undoneAt)
        {
            ShowChange(_last, mods.Library.Mods);
        }
    }

    private void ShowChange(HistoryChange? change, IEnumerable<LibraryModRow> mods)
    {
        if (change?.At > _askedAt)
        {
            ForgetAsked(change.At);
        }

        (IsUndone, CanUndo) = (false, change is { CanUndo: true });
        Text = change?.Text;
        At = change?.At;
        Note = change is SavesChange { Saves.IsUnfinished: true } ? SavesHistoryViewModel.SettleOnSaves : change?.Note;
        Mod = mods.FirstOrDefault(m => string.Equals(m.Id, change?.OnlyMod, StringComparison.OrdinalIgnoreCase));
    }

    // What was said of an older change isn't about a newer one, unless that's the line an undo of saves leaves: it's read
    // while the undo still runs, before it says how it went. A list read again is empty first, so At won't do.
    private void ForgetAsked(DateTimeOffset newer)
    {
        if (Asked is SavesPutBackViewModel { IsBusy: true })
        {
            _askedAt = newer;
        }
        else
        {
            Asked = null;
        }
    }
}
