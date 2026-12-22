namespace DAORework.Core.Saves;

/// <summary>
/// One file in a backup: where it goes under <c>Characters</c> (<c>/</c>-separated), how big it says it is, and when it
/// was last written. A backup made before 0.9.0 says when the backup was made instead.
/// </summary>
public sealed record SaveBackupEntry(string Path, long SizeBytes, DateTimeOffset WrittenAtUtc);
