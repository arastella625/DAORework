namespace DAORework.Core.Saves;

/// <summary>A file in the saves folder now, by its place under <c>Characters</c>. Its hash is read only where a backup has a file too.</summary>
public sealed record TodaysSaveFile(string Path, DateTimeOffset WrittenAtUtc, string? Sha256 = null);
