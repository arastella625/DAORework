namespace DAORework.App.ViewModels;

/// <summary>
/// A change that was undone: what it did, or null for one that stopped part way. <paramref name="count"/> is how many
/// went with it, the changes made since it included (<i>Undo to here</i>, P2.11-11), and <paramref name="leftInPlace"/>
/// the files kept as they were, since they changed after it.
/// </summary>
public sealed class ChangeUndoneEventArgs(string? change, int count = 1, IReadOnlyList<string>? leftInPlace = null) : EventArgs
{
    public string? Change { get; } = change;

    public int Count { get; } = count;

    public IReadOnlyList<string> LeftInPlace { get; } = leftInPlace ?? [];
}
