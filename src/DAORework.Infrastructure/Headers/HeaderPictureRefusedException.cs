using DAORework.Core.Common;

namespace DAORework.Infrastructure.Headers;

/// <summary>Carries why a picture can't be a header out of its reader; <see cref="HeaderPictureReader"/> turns it into a failure.</summary>
internal sealed class HeaderPictureRefusedException(Error error) : Exception(error.Message)
{
    public Error Error { get; } = error;
}
