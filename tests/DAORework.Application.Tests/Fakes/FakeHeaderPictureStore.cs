using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Headers;

namespace DAORework.Application.Tests.Fakes;

/// <summary>Answers with <see cref="Next"/> and remembers what it was given.</summary>
internal sealed class FakeHeaderPictureStore : IHeaderPictureStore
{
    public Result<HeaderPicture> Next { get; set; } = Result.Success(new HeaderPicture(1, 1, [TimeSpan.FromSeconds(1)], []));

    public List<object> Kept { get; } = [];

    public Task<Result<HeaderPicture>> KeepAsync(string sourcePath, CancellationToken cancellationToken = default) => Keep(sourcePath);

    public Task<Result<HeaderPicture>> KeepAsync(ReadOnlyMemory<byte> picture, CancellationToken cancellationToken = default) => Keep(picture);

    public Task<Result<HeaderPicture>> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Next);

    public Task<Result> SaveCopyAsync(ReadOnlyMemory<byte> picture, string path, CancellationToken cancellationToken = default)
    {
        Kept.Add((picture, path));
        return Task.FromResult(Result.Success());
    }

    private Task<Result<HeaderPicture>> Keep(object given)
    {
        Kept.Add(given);
        return Task.FromResult(Next);
    }
}
