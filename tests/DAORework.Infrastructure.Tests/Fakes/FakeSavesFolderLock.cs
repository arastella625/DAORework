using DAORework.Application.Abstractions;

namespace DAORework.Infrastructure.Tests.Fakes;

/// <summary>Locks on saves folders kept in memory, as strict as the real ones.</summary>
internal sealed class FakeSavesFolderLock : ISavesFolderLock
{
    public HashSet<string> Taken { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets or sets what another copy of DAORework does just before it's taken, once.</summary>
    public Action? JustBefore { get; set; }

    public IDisposable? TryTake(string savesFolder)
    {
        var meanwhile = JustBefore;
        JustBefore = null;
        meanwhile?.Invoke();
        return Taken.Add(savesFolder) ? new Hold(Taken, savesFolder) : null;
    }

    private sealed class Hold(HashSet<string> taken, string savesFolder) : IDisposable
    {
        public void Dispose() => taken.Remove(savesFolder);
    }
}
