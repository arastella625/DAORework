using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Mods.Library;
using DAORework.Core.Mods.Adoption;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// The <i>Add mods</i> sheet, from Home or Mods (ADR-0066 §3, M10): every new download, ticked unless it looks like
/// something already held (ADR-0039), with what each one is; files and folders from anywhere else; and one button that
/// adds what's ticked. What's added waits in the list, off. A download left unticked stays new, to be offered again.
/// While it's open it follows the downloads: a look when the window comes back, or a folder chosen, shows here too.
/// </summary>
public sealed partial class AddModsViewModel : PageViewModel
{
    private readonly LookBeforeAdding _look;
    private readonly Dictionary<string, HeldDownload?> _looked = [];

    public AddModsViewModel(NewDownloadsViewModel downloads, LookBeforeAdding look, ILogger<AddModsViewModel> logger)
        : base(logger)
    {
        ArgumentNullException.ThrowIfNull(downloads);
        Downloads = downloads;
        _look = look;
        Downloads.Rows.CollectionChanged += (_, _) => OnPropertyChanged(nameof(ButtonLabel));
        Downloads.PropertyChanged += (_, e) => DownloadsChanged(e.PropertyName);
        Downloads.Settings.PropertyChanged += (_, _) => OnPropertyChanged(nameof(NothingNew));
        Rows.CollectionChanged += (_, _) =>
        {
            Ticked(this, new PropertyChangedEventArgs(nameof(AddModRow.IsTicked)));
            OnPropertyChanged(nameof(NothingNew));
        };
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(IsBusy) or nameof(IsError))
            {
                OnPropertyChanged(nameof(NothingNew));
            }
        };
    }

    /// <summary>Gets what's in the downloads folder that's new (ADR-0034).</summary>
    public NewDownloadsViewModel Downloads { get; }

    /// <summary>Gets or sets what was found in the game, to tell a download that's there already.</summary>
    public Func<IReadOnlyList<AdoptionCandidate>>? FoundInGame { get; set; }

    /// <summary>Gets or sets how the ticked downloads are added: the Library's import, which returns what didn't get in.</summary>
    public Func<IReadOnlyList<string>, CancellationToken, Task<IReadOnlyList<string>>>? ImportAsync { get; set; }

    /// <summary>Gets or sets how what's in the game is managed in place of a second copy (ADR-0039).</summary>
    public Func<IReadOnlyList<HeldDownload>, CancellationToken, Task>? ManageInGameAsync { get; set; }

    /// <summary>Gets or sets how files from anywhere else are picked and added: the Library's own.</summary>
    public IAsyncRelayCommand? PickFiles { get; set; }

    /// <summary>Gets or sets how an extracted mod folder is picked and added: the Library's own.</summary>
    public IAsyncRelayCommand? PickFolder { get; set; }

    public ObservableCollection<AddModRow> Rows { get; } = [];

    [ObservableProperty]
    public partial bool IsOpen { get; private set; }

    /// <summary>Gets what <i>Add mods</i> says on Mods: how many new downloads are waiting, when any are.</summary>
    public string ButtonLabel => Downloads.Rows.Count == 0 ? "Add mods" : $"Add mods ({Downloads.Rows.Count} new)";

    public int TickedCount => Rows.Count(r => r.IsTicked);

    public bool CanAdd => TickedCount > 0;

    /// <summary>Gets what the main button says.</summary>
    public string AddLabel => TickedCount switch
    {
        0 => "Add",
        1 => "Add 1 mod",
        var n => $"Add {n} mods",
    };

    /// <summary>Gets the line in place of the list when there's nothing new, or null.</summary>
    public string? NothingNew => (Rows.Count > 0 || Downloads.IsError || IsError || IsBusy || Downloads.IsBusy, Downloads.Settings.Enabled) switch
    {
        (true, _) => null,
        (false, true) => "Nothing new in your downloads.",
        (false, false) => "DAORework isn't looking in your downloads. Settings, New downloads, can turn that on.",
    };

    [RelayCommand]
    private Task OpenAsync(CancellationToken cancellationToken)
    {
        Close();
        IsOpen = true; // At once, saying it's looking, while the downloads are listed.
        return GuardAsync(
            async token =>
            {
                await Downloads.LookAsync(token);
                await FillAsync(token);
            },
            cancellationToken);
    }

    // What each download is (ADR-0039) is looked at once, then the rows follow the downloads as they are now, each keeping its tick.
    private async Task FillAsync(CancellationToken token)
    {
        for (var unseen = Unseen(); unseen.Count > 0; unseen = Unseen())
        {
            var found = FoundInGame?.Invoke() ?? [];
            var held = await Task.Run(() => _look.ExecuteAsync(unseen, found, token), token);
            foreach (var path in unseen)
            {
                _looked[path] = held.FirstOrDefault(h => h.Path == path);
            }
        }

        if (!IsOpen || Downloads.IsBusy)
        {
            return; // Closed meanwhile, or a look under way that fills it again when it ends.
        }

        var ticks = Rows.ToDictionary(r => PathOf(r.Download), r => r.IsTicked);
        Rows.Clear();
        foreach (var download in Downloads.Rows)
        {
            var row = new AddModRow(download, _looked[PathOf(download)]);
            if (ticks.TryGetValue(PathOf(download), out var ticked))
            {
                row.IsTicked = ticked;
            }

            row.PropertyChanged += Ticked;
            Rows.Add(row);
        }

        List<string> Unseen() => [.. Downloads.Rows.Select(PathOf).Where(p => !_looked.ContainsKey(p))];
    }

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private Task AddAsync(CancellationToken cancellationToken) => GuardAsync(token => AddTickedAsync(Rows.Where(r => r.IsTicked), token), cancellationToken);

    // The other ticked downloads go in first, as ADR-0039 has it, then the takeover is planned.
    [RelayCommand]
    private Task ManageInsteadAsync(AddModRow row, CancellationToken cancellationToken) => GuardAsync(
        async token =>
        {
            await AddTickedAsync(Rows.Where(r => r.IsTicked && r != row), token);
            if (row.Held is { } held && ManageInGameAsync is { } manage)
            {
                await manage([held], token);
                await Downloads.AnsweredAsync([held.Path], token);
            }
        },
        cancellationToken);

    private async Task AddTickedAsync(IEnumerable<AddModRow> ticked, CancellationToken token)
    {
        var paths = ticked.Select(r => PathOf(r.Download)).ToList();
        Close();
        if (paths.Count == 0)
        {
            return;
        }

        var notAdded = ImportAsync is { } import ? await import(paths, token) : paths;
        await Downloads.AnsweredAsync([.. paths.Where(p => !notAdded.Contains(p))], token); // What failed is offered again (#181).
    }

    [RelayCommand]
    private async Task NotThisOneAsync(AddModRow row)
    {
        Rows.Remove(row);
        await Downloads.NotThisOneCommand.ExecuteAsync(row.Download);
    }

    [RelayCommand]
    private Task ChooseFilesAsync() => ElsewhereAsync(PickFiles);

    [RelayCommand]
    private Task ChooseFolderAsync() => ElsewhereAsync(PickFolder);

    [RelayCommand]
    private void Close()
    {
        IsOpen = false;
        Rows.Clear();
        _looked.Clear();
    }

    // The picker's own: what it picks is checked against what's held (ADR-0039) and added as Add mods always has.
    private Task ElsewhereAsync(IAsyncRelayCommand? pick)
    {
        Close();
        return pick?.ExecuteAsync(null) ?? Task.CompletedTask;
    }

    private static string PathOf(NewDownloadRow download) => download.Download.File.Path;

    // A look that ends, or a download dealt with, while the sheet is open shows here too.
    private void DownloadsChanged(string? property)
    {
        OnPropertyChanged(nameof(NothingNew));
        if (property == nameof(IsBusy) && !Downloads.IsBusy && IsOpen && !IsBusy)
        {
            _ = GuardAsync(FillAsync, CancellationToken.None);
        }
    }

    private void Ticked(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AddModRow.IsTicked))
        {
            OnPropertyChanged(nameof(TickedCount));
            OnPropertyChanged(nameof(AddLabel));
            AddCommand.NotifyCanExecuteChanged();
        }
    }
}
