using DAORework.Application.Abstractions;
using DAORework.Core.Common;

namespace DAORework.Application.Headers;

/// <summary><i>Save it</i> (ADR-0065 §7): writes the header DAORework carries where the player asked, to paint over.</summary>
public sealed class SaveHeaderStarter(IHeaderPictureStore pictures)
{
    public Task<Result> ExecuteAsync(HeaderStarter starter, string path, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(starter);
        ArgumentException.ThrowIfNullOrEmpty(path);
        return pictures.SaveCopyAsync(starter.Picture, path, cancellationToken);
    }
}
