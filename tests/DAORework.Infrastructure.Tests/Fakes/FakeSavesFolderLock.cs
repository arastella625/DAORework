using DAORework.Application.Abstractions;

namespace DAORework.Infrastructure.Tests.Fakes;

/// <summary>Locks on saves folders kept in memory, as strict as the real ones.</summary>
internal sealed class FakeSavesFolderLock : ISavesFolderLock
{
    public HashSet<string> Taken { get; } = new(StringComparer.OrdinalIgnoreCase);

    public IDisposable? TryTake(string savesFolder) => Taken.Add(savesFolder) ? new Hold(Taken, savesFolder) : null;

    private sealed class Hold(HashSet<string> taken, string savesFolder) : IDisposable
    {
        public void Dispose() => taken.Remove(savesFolder);
    }
}
