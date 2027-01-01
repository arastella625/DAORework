using DAORework.Application.Abstractions;

namespace DAORework.Application.Tests.Fakes;

/// <summary>A saves folder nothing else is ever using.</summary>
internal sealed class FreeSavesFolder : ISavesFolderLock, IDisposable
{
    public IDisposable TryTake(string savesFolder) => this;

    public void Dispose()
    {
    }
}
