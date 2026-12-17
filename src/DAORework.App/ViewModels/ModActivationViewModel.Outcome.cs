using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DAORework.Core.Mods.Planning;

namespace DAORework.App.ViewModels;

/// <content>What a change says once it is made: one line, and why some mods need a look behind <i>Details</i> (ADR-0050 §2).</content>
public sealed partial class ModActivationViewModel
{
    private const int PicturesShown = 5;

    /// <summary>Gets each mod the last change went on without, and why, while its message is on screen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasReasons))]
    public partial IReadOnlyList<string> Reasons { get; private set; } = [];

    public bool HasReasons => Reasons.Count > 0;

    /// <summary>Gets or sets what character creation gains, going from the mods in the first list to those in the second (ADR-0050 §4).</summary>
    public Func<IReadOnlyList<string>, IReadOnlyList<string>, string?>? WillGain { get; set; }

    /// <summary>Gets or sets a value indicating whether <i>Details</i> is open.</summary>
    [ObservableProperty]
    public partial bool ShowsReasons { get; set; }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPropertyChanged(e);
        if (e.PropertyName == nameof(StatusMessage))
        {
            (Reasons, ShowsReasons) = ([], false); // They belong to the message that has just gone.
        }
    }

    private void ShowWhatItIsFor(PlannedChange change)
    {
        Preview.Mods = [.. change.Mods.Take(PicturesShown)];
        var gain = WillGain?.Invoke(ActiveModIds, [.. ActiveModIds.Union(change.Mods.Select(m => m.Id), StringComparer.OrdinalIgnoreCase)]);
        Preview.Gain = gain is null ? null : gain + "."; // None for mods that are on already.
    }

    private void ReportDone(PlannedChange? planned)
    {
        if (planned is { LeftOut.Count: > 0 })
        {
            ReportLeftOut($"{(planned.Kind == ModChangeKind.Activate ? "Turned on" : "Turned off")} {Counted.Of(planned.Mods.Count, "mod")}.", planned.LeftOut);
        }
        else
        {
            ReportSuccess("Done. You can undo it in History.");
        }
    }

    private void ReportLeftOut(string done, IReadOnlyList<LeftOutMod> mods)
    {
        if (mods.Count == 1)
        {
            ReportStatus(LeftOut.Outcome(done, mods));
            return;
        }

        ReportStatus($"{done} {mods.Count} need a look.");
        Reasons = [.. mods.Select(m => $"{m.Title}: {m.Why}")];
    }
}
