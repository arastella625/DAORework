namespace DAORework.App.ViewModels;

/// <summary>
/// A change that was undone: what it did, or null for one that stopped part way. <paramref name="count"/> is how many
/// went with it, the changes made since it included (<i>Undo to here</i>, P2.11-11).
/// </summary>
public sealed class ChangeUndoneEventArgs(string? change, int count = 1) : EventArgs
{
    public string? Change { get; } = change;

    public int Count { get; } = count;
}
