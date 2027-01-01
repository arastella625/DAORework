using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>Where mods overlap</i> (ADR-0050 §5): what could break quests first, then what is combined so both work, then the
/// rest, and what makes no difference to play folded to one line with <i>Show</i>.
/// </summary>
public sealed partial class OverlapSections : ObservableObject
{
    /// <summary>Gets the files where a quest could break.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRisky))]
    public partial IReadOnlyList<FileConflictRow> Risky { get; private set; } = [];

    /// <summary>Gets the files merged into one, so every mod's part works.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCombined))]
    public partial IReadOnlyList<FileConflictRow> Combined { get; private set; } = [];

    /// <summary>Gets the files of a kind whose risk isn't known.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOther))]
    public partial IReadOnlyList<FileConflictRow> Other { get; private set; } = [];

    /// <summary>Gets the files that only change how things look, or are the same in each mod.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHarmless), nameof(HarmlessLine))]
    public partial IReadOnlyList<FileConflictRow> Harmless { get; private set; } = [];

    /// <summary>Gets or sets a value indicating whether the harmless ones are unfolded.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HarmlessLabel))]
    public partial bool ShowsHarmless { get; set; }

    public bool HasRisky => Risky.Count > 0;

    public bool HasCombined => Combined.Count > 0;

    public bool HasOther => Other.Count > 0;

    public bool HasHarmless => Harmless.Count > 0;

    /// <summary>Gets the one line the harmless ones are folded to.</summary>
    public string HarmlessLine
    {
        get
        {
            var files = Harmless.Sum(r => r.FileCount);
            return Harmless.Any(r => r.SameContent)
                ? $"{Counted.Of(files, "file")} can't hurt: only looks, or the same in each mod."
                : $"{Counted.Of(files, "file")} only {(files == 1 ? "changes" : "change")} how things look.";
        }
    }

    public string HarmlessLabel => ShowsHarmless ? "Hide" : "Show";

    /// <summary>Sorts <paramref name="rows"/> into the sections, each in the order given.</summary>
    public void Show(IReadOnlyList<FileConflictRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        Combined = [.. rows.Where(r => r.IsCombined)];
        var rest = rows.Where(r => !r.IsCombined).ToList();
        Risky = [.. rest.Where(r => r.IsRisky)];
        Harmless = [.. rest.Where(r => r.IsHarmless)];
        Other = [.. rest.Where(r => !r.IsRisky && !r.IsHarmless)];
    }

    [RelayCommand]
    private void ToggleHarmless() => ShowsHarmless = !ShowsHarmless;
}
