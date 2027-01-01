using DAORework.Application.Abstractions;

namespace DAORework.App.ViewModels;

/// <summary>
/// The Mods tab's refreshes of its panels (ADR-0061). With reading off the window's thread, a profile picked or a change
/// made while a refresh runs would start another beside it, and the older one could show last. So each waits for the one
/// asked for before it, and runs inside one reading of the Library (ADR-0059). One asked for inside another runs at once.
/// </summary>
public sealed class PanelRefreshes(ILibraryReading reading)
{
    private readonly AsyncLocal<Turn?> _current = new();
    private Task _last = Task.CompletedTask;

    /// <summary>Runs <paramref name="refresh"/> once every refresh asked for before it has ended.</summary>
    public Task RunAsync(Func<Task> refresh)
    {
        ArgumentNullException.ThrowIfNull(refresh);
        if (_current.Value is { Ended: false })
        {
            return refresh();
        }

        _last = AfterAsync(_last, refresh);
        return _last;
    }

    private async Task AfterAsync(Task before, Func<Task> refresh)
    {
        await Task.WhenAny(before); // However it ended: whoever asked for it hears how.
        var turn = new Turn();
        _current.Value = turn; // Only this refresh's own flow, and only until it ends: work it started that runs on waits its turn.
        try
        {
            using var opened = reading.Begin();
            await refresh();
        }
        finally
        {
            turn.Ended = true;
        }
    }

    private sealed class Turn
    {
        public bool Ended { get; set; }
    }
}
