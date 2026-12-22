using DAORework.Core.Saves;

namespace DAORework.App.ViewModels;

/// <summary>One time saves were put back, in History (ADR-0068 §4): <i>Put back your saves from Today, 18:05</i>, with <i>Undo</i>. The undo of one says <i>Put back the saves you had before</i>.</summary>
/// <param name="Change">The put-back.</param>
/// <param name="IsUnfinished">Whether one stopped part way, which has to be settled before any is undone.</param>
public sealed record SavesPutBackRow(SavesPutBackChange Change, bool IsUnfinished)
{
    public DateTimeOffset At => Change.At;

    public DateTimeOffset? SavesFrom => Change.SavesFrom;

    public bool IsBackToBefore => Change.IsBackToBefore;

    public bool SaysTime => Change.SavesFrom is not null && !IsBackToBefore;

    public bool SaysNoTime => Change.SavesFrom is null;

    public bool OffersUndo => Change.CanUndo && !IsUnfinished;

    /// <summary>Gets a value indicating whether the backup the saves came from has gone, so there's no <i>Undo</i>.</summary>
    public bool BackupRemoved => !Change.CanUndo;
}
