namespace DAORework.App.ViewModels;

/// <summary>A change that was undone: what it did, or null for one that stopped part way.</summary>
public sealed class ChangeUndoneEventArgs(string? change) : EventArgs
{
    public string? Change { get; } = change;
}
