namespace DAORework.Application.Saves;

/// <summary>How many saves the profile has, and how many were saved since its newest backup (M5).</summary>
/// <param name="Saves">Every save under the profile's <c>Characters</c> folder.</param>
/// <param name="NotBackedUp">Those changed since the newest backup: all of them when there is none.</param>
/// <param name="HasBackups">Whether there is a backup at all.</param>
public sealed record SavesNotBackedUp(int Saves, int NotBackedUp, bool HasBackups)
{
    /// <summary>Gets a value indicating whether the newest backup was taken before a put-back, so the saves put back are in an older one.</summary>
    public bool NewestIsBeforePutBack { get; init; }
}
