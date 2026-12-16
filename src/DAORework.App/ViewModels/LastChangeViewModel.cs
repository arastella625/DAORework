using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>Last change</i> on Home (ADR-0066 §2): the newest change to mods or fixes, the mod it was about, and <i>Undo</i>,
/// which asks first. Once undone it says so, until a newer change is made. It asks the same way out of a change that stopped.
/// </summary>
public sealed partial class LastChangeViewModel : ObservableObject
{
    private ModsTabViewModel? _mods;
    private FixStatusViewModel? _fixes;
    private (BackupRow Row, RecoverableChangesViewModel Where)? _last;
    private DateTimeOffset _undoneAt;

    /// <summary>Gets what it did, such as <i>Turned on Blue Hair</i>, or null when nothing has been changed yet.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOne))]
    public partial string? Text { get; private set; }

    [ObservableProperty]
    public partial DateTimeOffset? At { get; private set; }

    /// <summary>Gets the mod it was about, whose picture or crest shows, or null when it was about more than one or a fix.</summary>
    [ObservableProperty]
    public partial LibraryModRow? Mod { get; private set; }

    /// <summary>Gets a value indicating whether it has just been undone.</summary>
    [ObservableProperty]
    public partial bool IsUndone { get; private set; }

    /// <summary>Gets the changes Home asked something of, whose answer it shows as History does, or null.</summary>
    [ObservableProperty]
    public partial RecoverableChangesViewModel? Asked { get; private set; }

    /// <summary>Gets a value indicating whether a change stopped part way: the headline has its two ways out, so this waits.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOne))]
    public partial bool HasStopped { get; private set; }

    public bool HasOne => Text is not null && !HasStopped;

    /// <summary>Follows the Mods and Fixes tabs' changes.</summary>
    public void Watch(ModsTabViewModel mods, FixStatusViewModel fixes)
    {
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(fixes);
        (_mods, _fixes) = (mods, fixes);
        NotifyCollectionChangedEventHandler changed = (_, _) => Show();
        mods.Changes.Backups.CollectionChanged += changed;
        fixes.Backups.CollectionChanged += changed;
        mods.Library.Mods.CollectionChanged += changed; // Its picture comes with its row.
        foreach (var changes in new RecoverableChangesViewModel[] { mods.Changes, fixes })
        {
            changes.Undone += (_, e) => ShowUndone(e.Change);
            changes.PropertyChanged += (_, _) => HasStopped = mods.Changes.ChangeUnfinished || fixes.ChangeUnfinished;
        }

        Show();
    }

    /// <summary>Goes back to the newest change there is, as another profile is chosen.</summary>
    public void Forget()
    {
        (IsUndone, Asked) = (false, null);
        Show();
    }

    /// <summary>Asks to finish the change that stopped, whether it was to mods or to fixes.</summary>
    public void AskToFinish() => Ask(Stopped())?.AskToFinishCommand.Execute(null);

    /// <summary>Asks to put back the change that stopped.</summary>
    public void AskToPutBack() => Ask(Stopped())?.AskToPutBackCommand.Execute(null);

    [RelayCommand]
    private Task UndoAsync() => _last is { } last ? Ask(last.Where)!.RollBackToCommand.ExecuteAsync(last.Row) : Task.CompletedTask;

    private static (BackupRow Row, RecoverableChangesViewModel Where)? Newest(params RecoverableChangesViewModel[] changes) =>
        changes.SelectMany(where => where.Backups.Select(row => ((BackupRow Row, RecoverableChangesViewModel Where)?)(row, where)))
            .MaxBy(entry => entry!.Value.Row.At);

    private RecoverableChangesViewModel? Stopped() => _mods is { Changes.ChangeUnfinished: true } mods ? mods.Changes : _fixes;

    private RecoverableChangesViewModel? Ask(RecoverableChangesViewModel? changes) => Asked = changes;

    // Told before the lists are read again, so the newest change is still the one before the undo.
    private void ShowUndone(string? change)
    {
        _undoneAt = _last?.Row.At ?? DateTimeOffset.MinValue;
        (Text, At, Mod, IsUndone) = ($"Undone: {change ?? "the change that stopped"}", null, null, true);
    }

    private void Show()
    {
        if (_mods is not { } mods || _fixes is not { } fixes)
        {
            return;
        }

        _last = Newest(mods.Changes, fixes);
        if (!IsUndone || _last?.Row.At > _undoneAt)
        {
            ShowRow(_last?.Row, mods.Library.Mods);
        }
    }

    private void ShowRow(BackupRow? row, IEnumerable<LibraryModRow> mods)
    {
        if (row?.At > At || IsUndone)
        {
            Asked = null; // What was said of an older change isn't about this one.
        }

        IsUndone = false;
        Text = row is null ? null : row.Change ?? "A change";
        At = row?.At;
        Mod = mods.FirstOrDefault(m => string.Equals(m.Id, row?.OnlyMod, StringComparison.OrdinalIgnoreCase));
    }
}
