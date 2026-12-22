using DAORework.Application.Abstractions;

namespace DAORework.Infrastructure.Tests.Fakes;

internal sealed class FakeDiskSpace : IDiskSpace
{
    /// <summary>Gets the free bytes by the folder asked about; any other doesn't say.</summary>
    public Dictionary<string, long> Free { get; } = new(StringComparer.OrdinalIgnoreCase);

    public long? FreeAt(string folder) => Free.TryGetValue(folder, out var free) ? free : null;
}
