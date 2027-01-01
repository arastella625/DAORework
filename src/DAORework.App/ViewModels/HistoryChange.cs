namespace DAORework.App.ViewModels;

/// <summary>
/// One change that can be undone, whichever tab made it, as History lists it and Home's <i>Last change</i> shows it
/// (ADR-0066 §5): a mod or fix turned on or off (<see cref="FilesChange"/>), or saves put back (<see cref="SavesChange"/>).
/// </summary>
/// <param name="Kind">What it was made to.</param>
/// <param name="At">When it was made.</param>
public abstract record HistoryChange(HistoryKind Kind, DateTimeOffset At)
{
    /// <summary>Gets what it did as of now, such as <i>Turned on Blue Hair</i>.</summary>
    public abstract string Text { get; }

    /// <summary>Gets the tab's page that undoes it, whose words say how that went.</summary>
    public abstract PageViewModel Where { get; }

    /// <summary>Gets the changes an undo of this one takes, newest first, itself among them.</summary>
    public virtual IReadOnlyList<HistoryChange> Chain => [this];

    /// <summary>Gets a value indicating whether an undo takes this one alone, so its button says <i>Undo</i>, not <i>Undo to here</i>.</summary>
    public virtual bool UndoesAlone => true;

    public virtual bool CanUndo => true;

    /// <summary>Gets why it can't be undone, or null.</summary>
    public virtual string? Note => null;

    /// <summary>Gets the id of the mod it was about, when it was about one alone.</summary>
    public virtual string? OnlyMod => null;

    /// <summary>Asks on a sheet, before anything is undone.</summary>
    public abstract Task AskToUndoAsync();
}
