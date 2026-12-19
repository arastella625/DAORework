using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Looks;

namespace DAORework.App.Tests.Fakes;

/// <summary>Holds the first save, as a slow disk would, until <see cref="Release"/>; the rest go straight through.</summary>
internal sealed class HeldLookStore(ILookStore inner) : ILookStore, IDisposable
{
    private readonly ManualResetEventSlim _gate = new();
    private int _saves;
    private int _done;

    /// <summary>Gets how many saves have started.</summary>
    public int Saves => Volatile.Read(ref _saves);

    /// <summary>Gets how many saves have been written.</summary>
    public int Done => Volatile.Read(ref _done);

    public void Release() => _gate.Set();

    public void Dispose() => _gate.Dispose();

    public Task<LookListing> ListAsync(CancellationToken cancellationToken = default) => inner.ListAsync(cancellationToken);

    public Task<Result<Look>> LoadAsync(string lookId, CancellationToken cancellationToken = default) => inner.LoadAsync(lookId, cancellationToken);

    public async Task SaveAsync(Look look, CancellationToken cancellationToken = default)
    {
        if (Interlocked.Increment(ref _saves) == 1)
        {
            await Task.Run(() => _gate.Wait(TimeSpan.FromSeconds(10), cancellationToken), cancellationToken);
        }

        await inner.SaveAsync(look, cancellationToken);
        Interlocked.Increment(ref _done);
    }

    public Task DeleteAsync(string lookId, CancellationToken cancellationToken = default) => inner.DeleteAsync(lookId, cancellationToken);
}
