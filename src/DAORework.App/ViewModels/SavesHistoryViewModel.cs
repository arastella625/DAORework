using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DAORework.App.Views;
using DAORework.Application.Saves;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>Every time saves were put back, for History, and whether the last one stopped part way, for Saves (ADR-0068 §3, §4).</summary>
public sealed partial class SavesHistoryViewModel : PageViewModel
{
    /// <summary>Where its ways out are, said by History and by Home, which have none.</summary>
    public const string SettleOnSaves = "Putting saves back didn't finish. Choose what to do on Saves.";

    private readonly ListSavesPutBacks _list;
    private readonly TimeProvider _clock;
    private int _reads;

    public SavesHistoryViewModel(ListSavesPutBacks list, SavesPutBackViewModel putBack, TimeProvider clock, ILogger<SavesHistoryViewModel> logger)
        : base(logger)
    {
        _list = list;
        _clock = clock;
        PutBack = putBack;
    }

    /// <summary>Gets what asks before saves are put back, and puts them back.</summary>
    public SavesPutBackViewModel PutBack { get; }

    /// <summary>Gets the put-backs, newest first.</summary>
    public ObservableCollection<SavesPutBackRow> Changes { get; } = [];

    /// <summary>Gets a value indicating whether one stopped part way, so nothing else can be done with the saves yet.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSettle))]
    public partial bool IsUnfinished { get; private set; }

    /// <summary>Gets the one that stopped when it can be neither finished nor taken back, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSettle))]
    public partial SavesStuck? Stuck { get; private set; }

    /// <summary>Gets what Saves says about the choice between the two ways out.</summary>
    [ObservableProperty]
    public partial string? SettleWords { get; private set; }

    /// <summary>Gets a value indicating whether the one that stopped has its two ways out.</summary>
    public bool CanSettle => IsUnfinished && Stuck is null;

    /// <summary>What one did, as of now: the day its saves are from is <i>Today</i> only today.</summary>
    public string Says(SavesPutBackRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return row.Change switch
        {
            { IsBackToBefore: true } => SavesPutBackWords.BeforeTitle,
            { SavesFrom: { } from } => $"Put back your saves from {FriendlyTime.At(TimeZoneInfo.ConvertTime(from, _clock.LocalTimeZone), _clock.GetLocalNow())}",
            _ => "Put back your saves",
        };
    }

    public void Load(string? profileName)
    {
        _reads++;
        PutBack.Load(profileName);
        Changes.Clear();
        (Stuck, IsUnfinished) = (null, false);
        ReportSuccess(string.Empty);
    }

    /// <summary>Reads them again.</summary>
    public Task RefreshAsync(CancellationToken cancellationToken = default) => GuardAsync(ReadAsync, cancellationToken);

    private async Task ReadAsync(CancellationToken cancellationToken)
    {
        if (PutBack.ProfileName is not { } profile)
        {
            return;
        }

        var read = ++_reads;
        var listed = await Task.Run(() => _list.ExecuteAsync(new ListSaveBackupsRequest(profile), cancellationToken), cancellationToken);
        if (read != _reads)
        {
            return; // A later read, or another profile's, has started: what this one saw is older.
        }

        if (!listed.TryGetValue(out var putBacks, out var error))
        {
            ReportError(error);
            return;
        }

        (Stuck, IsUnfinished) = (SavesStuck.Of(putBacks, profile), putBacks.IsUnfinished);
        SettleWords = putBacks.HasBothSets
            ? "Nothing is lost: DAORework has both sets of saves. Choose which ones you want before you play."
            : "One of the two backups is gone. A save that's in no backup stays as it is, whichever you choose.";
        Changes.Clear();
        foreach (var change in putBacks.Changes)
        {
            Changes.Add(new SavesPutBackRow(change, putBacks.IsUnfinished));
        }
    }
}
