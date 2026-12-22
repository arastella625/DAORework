using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DAORework.Application.Saves;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>Every time saves were put back, for History, and whether the last one stopped part way, for Saves (ADR-0068 §3, §4).</summary>
public sealed partial class SavesHistoryViewModel : PageViewModel
{
    private readonly ListSavesPutBacks _list;
    private int _reads;

    public SavesHistoryViewModel(ListSavesPutBacks list, SavesPutBackViewModel putBack, ILogger<SavesHistoryViewModel> logger)
        : base(logger)
    {
        _list = list;
        PutBack = putBack;
    }

    /// <summary>Gets what asks before saves are put back, and puts them back.</summary>
    public SavesPutBackViewModel PutBack { get; }

    /// <summary>Gets the put-backs, newest first.</summary>
    public ObservableCollection<SavesPutBackRow> Changes { get; } = [];

    [ObservableProperty]
    public partial bool IsUnfinished { get; private set; }

    public void Load(string? profileName)
    {
        _reads++;
        PutBack.Load(profileName);
        Changes.Clear();
        IsUnfinished = false;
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

        IsUnfinished = putBacks.IsUnfinished;
        Changes.Clear();
        foreach (var change in putBacks.Changes)
        {
            Changes.Add(new SavesPutBackRow(change, putBacks.IsUnfinished));
        }
    }
}
