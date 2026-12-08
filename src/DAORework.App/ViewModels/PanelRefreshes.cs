using DAORework.Application.Abstractions;

namespace DAORework.App.ViewModels;

/// <summary>
/// The Mods tab's refreshes of its panels (ADR-0061). With reading off the window's thread, a profile picked or a change
/// made while a refresh runs would start another beside it, and the older one could show last. So each waits for the one
/// asked for before it, and runs inside one reading of the Library (ADR-0059). One asked for inside another runs at once.
/// </summary>
public sealed class PanelRefreshes(ILibraryReading reading)
{
    private readonly AsyncLocal<bool> _inside = new();
    private Task _last = Task.CompletedTask;

    /// <summary>Runs <paramref name="refresh"/> once every refresh asked for before it has ended.</summary>
    public Task RunAsync(Func<Task> refresh)
    {
        ArgumentNullException.ThrowIfNull(refresh);
        if (_inside.Value)
        {
            return refresh();
        }

        _last = AfterAsync(_last, refresh);
        return _last;
    }

    private async Task AfterAsync(Task before, Func<Task> refresh)
    {
        await Task.WhenAny(before); // However it ended: whoever asked for it hears how.
        _inside.Value = true; // Only for this refresh's own flow.
        using var opened = reading.Begin();
        await refresh();
    }
}
