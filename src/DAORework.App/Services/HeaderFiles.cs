using Avalonia.Platform;
using DAORework.Application.Headers;
using DAORework.Core.Common;

namespace DAORework.App.Services;

/// <summary>
/// The files a header of the player's own comes from and goes to (ADR-0065): the one they choose, the copy kept, and the
/// one the App carries, to try or to paint over. Each is read off the window's thread (ADR-0061).
/// </summary>
public sealed class HeaderFiles(LoadHeader load, ChooseHeader choose, UseHeaderStarter tryOurs, SaveHeaderStarter save)
{
    /// <summary>What the App's own is called, wherever it is saved or shown.</summary>
    public const string StarterName = "sleeping-ridge.aseprite";

    public Task<Result<OwnHeader?>> LoadAsync(CancellationToken cancellationToken) => Task.Run(() => load.ExecuteAsync(cancellationToken), cancellationToken);

    public Task<Result<OwnHeader>> ChooseAsync(string path, CancellationToken cancellationToken) =>
        Task.Run(() => choose.ExecuteAsync(path, cancellationToken), cancellationToken);

    public Task<Result<OwnHeader>> TryOursAsync(CancellationToken cancellationToken) =>
        Task.Run(() => tryOurs.ExecuteAsync(ReadStarter(), cancellationToken), cancellationToken);

    public Task<Result> SaveOursAsync(string path, CancellationToken cancellationToken) =>
        Task.Run(() => save.ExecuteAsync(ReadStarter(), path, cancellationToken), cancellationToken);

    private static HeaderStarter ReadStarter()
    {
        using var stream = AssetLoader.Open(new Uri("avares://DAORework.App/Assets/Header/" + StarterName));
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return new HeaderStarter(copy.ToArray(), StarterName);
    }
}
