using DAORework.Application.Abstractions;

namespace DAORework.Cli.Tests.Fakes;

/// <summary>A disk that doesn't say how much is free, so nothing is refused for it: the made-up one has none.</summary>
internal sealed class RoomyDisk : IDiskSpace
{
    public long? FreeAt(string folder) => null;
}
