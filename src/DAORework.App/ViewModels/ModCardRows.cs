using System.ComponentModel;

namespace DAORework.App.ViewModels;

/// <summary>
/// The cards on Mods (ADR-0050 §5) in rows as wide as the list, so only the rows on screen are built, as only the rows
/// of <i>List</i> on screen are (P2.6-49). While <i>List</i> shows there are none, so a search builds no cards.
/// </summary>
public sealed class ModCardRows
{
    /// <summary>A card's width and the gap after it.</summary>
    public const double CardWidth = 228;

    private readonly IReadOnlyList<LibraryModRow> _mods;
    private readonly ModsLayoutViewModel _layout;

    public ModCardRows(RowList<LibraryModRow> mods, ModsLayoutViewModel layout)
    {
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(layout);
        (_mods, _layout) = (mods, layout);
        mods.CollectionChanged += (_, _) => Fill();
        ((INotifyPropertyChanged)layout).PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ModsLayoutViewModel.AsCards))
            {
                Fill();
            }
        };
    }

    public RowList<ModCardRow> Rows { get; } = [];

    /// <summary>Gets how many cards fit across.</summary>
    public int Columns { get; private set; } = 3;

    /// <summary>Fits the rows to the list's width.</summary>
    public void FitTo(double width)
    {
        var columns = Math.Max(1, (int)(width / CardWidth));
        if (width > 0 && columns != Columns)
        {
            Columns = columns;
            Fill();
        }
    }

    /// <summary>The row that holds <paramref name="mod"/>'s card.</summary>
    public ModCardRow? RowOf(LibraryModRow mod) => Rows.FirstOrDefault(r => r.Mods.Contains(mod));

    private void Fill() => Rows.ReplaceAll(_layout.AsCards ? _mods.Chunk(Columns).Select(c => new ModCardRow(c)) : []);
}
