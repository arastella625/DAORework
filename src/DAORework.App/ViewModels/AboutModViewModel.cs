using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Core.Mods.Library;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>About this mod</i> (ADR-0050 §3): a mod's own sheet, down the window's right with the list still beside it, and
/// <i>Previous</i> and <i>Next</i> go through that list (ADR-0066 §3). The row stays one line, and the rest is here.
/// The sheet follows the Library, so reading it again shows the same mod's new row, and a mod that has gone closes it.
/// </summary>
public sealed partial class AboutModViewModel : ObservableObject
{
    private readonly ObservableCollection<LibraryModRow> _mods;

    public AboutModViewModel(ObservableCollection<LibraryModRow> mods)
    {
        ArgumentNullException.ThrowIfNull(mods);
        _mods = mods;
        _mods.CollectionChanged += Follow;
    }

    /// <summary>Raised as a mod is opened, from the list or from the mod beside it.</summary>
    public event EventHandler? Opened;

    /// <summary>Raised as the sheet closes, so the list can go to the mod it showed last.</summary>
    public event EventHandler? Closed;

    /// <summary>Gets or sets the list as it shows now, searched and sorted, which <i>Previous</i> and <i>Next</i> go through.</summary>
    public ObservableCollection<LibraryModRow> Listed
    {
        get;
        set
        {
            field.CollectionChanged -= ListChanged;
            field = value;
            field.CollectionChanged += ListChanged;
            ListChanged(null, null);
        }
    }

        = [];

    /// <summary>Gets the mod shown, or null when the sheet is closed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpen), nameof(Kind), nameof(Byline))]
    [NotifyCanExecuteChangedFor(nameof(PreviousCommand), nameof(NextCommand))]
    public partial LibraryModRow? Mod { get; private set; }

    /// <summary>Gets or sets a value indicating whether <i>Details</i> is open.</summary>
    [ObservableProperty]
    public partial bool ShowsDetails { get; set; }

    /// <summary>Gets the pictures the mod came with (ADR-0049, P2.10-04).</summary>
    public ModPicturesViewModel Pictures { get; } = new();

    public bool IsOpen => Mod is not null;

    /// <summary>Gets who made it, as <i>By ...</i>, or null when the mod doesn't say.</summary>
    public string? Byline => Mod?.Author is { } author ? $"By {author}" : null;

    /// <summary>Gets what kind of mod it is, in docs/VOICE.md's words, as its <i>Details</i> says it.</summary>
    public string Kind => Mod?.ModKind switch
    {
        null => string.Empty,
        ModKind.GameProgram => "Runs in the game",
        ModKind.AddIn => "Add-in",
        _ => "Override mod",
    };

    /// <summary>Gets the mod the sheet showed last, so closing it can bring its row into view.</summary>
    public LibraryModRow? LastShown { get; private set; }

    // A new row for the same mod, after the Library reads again, keeps the pictures already shown.
    partial void OnModChanged(LibraryModRow? oldValue, LibraryModRow? newValue)
    {
        if (oldValue?.Id != newValue?.Id || !(oldValue?.Pictures ?? []).SequenceEqual(newValue?.Pictures ?? []))
        {
            Pictures.ShowCommand.Execute(newValue);
        }
    }

    [RelayCommand]
    private void Open(LibraryModRow mod)
    {
        ArgumentNullException.ThrowIfNull(mod);
        ShowsDetails = false;
        Mod = mod;
        Opened?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand(CanExecute = nameof(HasPrevious))]
    private void Previous() => OpenBeside(-1);

    [RelayCommand(CanExecute = nameof(HasNext))]
    private void Next() => OpenBeside(1);

    private bool HasPrevious() => Beside(-1) is not null;

    private bool HasNext() => Beside(1) is not null;

    private void OpenBeside(int by)
    {
        if (Beside(by) is { } mod)
        {
            Open(mod);
        }
    }

    // None for a mod a search has left out meanwhile.
    private LibraryModRow? Beside(int by) =>
        Mod is { } shown && Listed.IndexOf(shown) is >= 0 and var at ? Listed.ElementAtOrDefault(at + by) : null;

    private void ListChanged(object? sender, NotifyCollectionChangedEventArgs? e)
    {
        PreviousCommand.NotifyCanExecuteChanged();
        NextCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void Close()
    {
        if (Mod is null)
        {
            return;
        }

        LastShown = Mod;
        Mod = null;
        Closed?.Invoke(this, EventArgs.Empty);
    }

    // The Library replaces its rows when it reads again; the sheet moves to the same mod's new row, or closes.
    private void Follow(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (Mod is not { } shown)
        {
            return;
        }

        if (_mods.FirstOrDefault(m => m.Id == shown.Id) is { } same)
        {
            Mod = same;
        }
        else
        {
            Close();
        }
    }
}
