namespace DAORework.App.ViewModels;

/// <summary>What is asked about a player's saves before anything replaces them (ADR-0068 §2), on a sheet over the window.</summary>
/// <param name="Title">What it is.</param>
/// <param name="BackedUp">When the saves that go back were backed up, or null when it isn't said.</param>
/// <param name="Lines">What it does, a sentence each.</param>
/// <param name="Details">Every file and what happens to it, under <i>Show details</i>.</param>
/// <param name="Button">What the main button says, or null when there's nothing to do.</param>
public sealed record SavesQuestion(string Title, DateTimeOffset? BackedUp, IReadOnlyList<string> Lines, IReadOnlyList<string> Details, string? Button)
{
    public bool HasSomethingToDo => Button is not null;

    public bool HasDetails => Details.Count > 0;

    public string CloseButton => HasSomethingToDo ? "Cancel" : "Close";
}
