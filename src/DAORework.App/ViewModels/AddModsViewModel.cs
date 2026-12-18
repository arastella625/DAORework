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
/// </summary>
public sealed partial class AddModsViewModel : PageViewModel
{
    private readonly LookBeforeAdding _look;

    public AddModsViewModel(NewDownloadsViewModel downloads, LookBeforeAdding look, ILogger<AddModsViewModel> logger)
        : base(logger)
    {
        ArgumentNullException.ThrowIfNull(downloads);
        Downloads = downloads;
        _look = look;
        Downloads.Rows.CollectionChanged += (_, _) => OnPropertyChanged(nameof(ButtonLabel));
        Rows.CollectionChanged += (_, _) => Counted();
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(IsBusy))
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
    public string? NothingNew => (Rows.Count > 0 || Downloads.IsError || IsBusy, Downloads.Settings.Enabled) switch
    {
        (true, _) => null,
        (false, true) => "Nothing new in your downloads.",
        (false, false) => "DAORework isn't looking in your downloads. Settings, New downloads, can turn that on.",
    };

    [RelayCommand]
    private Task OpenAsync(CancellationToken cancellationToken)
    {
        Rows.Clear();
        IsOpen = true; // At once, saying it's looking, while the downloads are listed.
        return GuardAsync(LookAsync, cancellationToken);
    }

    private async Task LookAsync(CancellationToken token)
    {
        await Downloads.LookAsync(token);
        var paths = Downloads.Rows.Select(r => r.Download.File.Path).ToList();
        var found = FoundInGame?.Invoke() ?? [];
        var held = paths.Count == 0 ? [] : await Task.Run(() => _look.ExecuteAsync(paths, found, token), token);
        foreach (var download in Downloads.Rows)
        {
            Rows.Add(new AddModRow(download, held.FirstOrDefault(h => h.Path == download.Download.File.Path)));
        }
    }

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private Task AddAsync(CancellationToken cancellationToken) => GuardAsync(
        async token =>
        {
            var paths = Rows.Where(r => r.IsTicked).Select(r => r.Download.Download.File.Path).ToList();
            Close();
            var notAdded = ImportAsync is { } import ? await import(paths, token) : paths;
            await Downloads.AnsweredAsync([.. paths.Where(p => !notAdded.Contains(p))], token); // What failed is offered again (#181).
        },
        cancellationToken);

    [RelayCommand]
    private Task ManageInsteadAsync(AddModRow row, CancellationToken cancellationToken) => GuardAsync(
        async token =>
        {
            Rows.Remove(row);
            if (row.Held is { } held && ManageInGameAsync is { } manage)
            {
                Close();
                await manage([held], token);
                await Downloads.AnsweredAsync([held.Path], token);
            }
        },
        cancellationToken);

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
    }

    // The picker's own: what it picks is checked against what's held (ADR-0039) and added as Add mods always has.
    private Task ElsewhereAsync(IAsyncRelayCommand? pick)
    {
        Close();
        return pick?.ExecuteAsync(null) ?? Task.CompletedTask;
    }

    private void Counted()
    {
        foreach (var row in Rows)
        {
            row.PropertyChanged -= Ticked;
            row.PropertyChanged += Ticked;
        }

        Ticked(this, new PropertyChangedEventArgs(nameof(AddModRow.IsTicked)));
        OnPropertyChanged(nameof(NothingNew));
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
