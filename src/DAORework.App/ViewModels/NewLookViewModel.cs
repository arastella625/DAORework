using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Core.Looks;

namespace DAORework.App.ViewModels;

/// <summary>
/// The sheet <i>Make your own</i> opens (owner, 2026-12-20: <i>Ask for a name</i>): the new look's name, a free one
/// filled in. A name is checked as the look's own name box checks it, and against the looks already there; <i>Cancel</i>
/// makes nothing. Its answer is given once, however often <i>Make it</i> is pressed.
/// </summary>
public sealed partial class NewLookViewModel : ObservableObject
{
    private TaskCompletionSource<string?>? _answer;
    private IReadOnlyCollection<string> _taken = [];

    [ObservableProperty]
    public partial bool IsAsking { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    public partial string? Problem { get; private set; }

    public bool HasProblem => Problem is not null;

    /// <summary>Gets or sets the name typed, which starts as a free one.</summary>
    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    /// <summary>Opens the sheet with <paramref name="suggested"/> filled in.</summary>
    /// <returns>The name chosen, or null when the player cancels.</returns>
    public Task<string?> AskAsync(string suggested, IReadOnlyCollection<string> taken)
    {
        _answer?.TrySetResult(null); // Never two at once: the list asks again only once this one is answered.
        _answer = new TaskCompletionSource<string?>();
        _taken = taken;
        (Name, Problem, IsAsking) = (suggested, null, true);
        return _answer.Task;
    }

    [RelayCommand]
    private void MakeIt()
    {
        if (_answer is null)
        {
            return; // Answered already: a press after the first, or a key held down.
        }

        if (!LookNames.ValidName(Name).TryGetValue(out var name, out _))
        {
            Problem = $"Give it a name of 1 to {Look.MaxNameLength} letters.";
            return;
        }

        if (_taken.Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            Problem = $"You already have a look called {name}. Give this one another name.";
            return;
        }

        Answer(name);
    }

    [RelayCommand]
    private void Cancel() => Answer(null);

    private void Answer(string? name)
    {
        (IsAsking, Problem) = (false, null);
        var answer = _answer;
        _answer = null; // First: what waits on the answer runs inside TrySetResult, and may ask again at once.
        answer?.TrySetResult(name);
    }

    partial void OnNameChanged(string value) => Problem = null; // Typing again clears what was wrong with the last.
}
