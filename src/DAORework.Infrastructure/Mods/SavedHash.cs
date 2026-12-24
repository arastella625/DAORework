namespace DAORework.Infrastructure.Mods;

/// <summary>One file's hash, with the length and last-write time it had when it was read.</summary>
public sealed record SavedHash(string Path, long Length, DateTime Written, string Sha256);
