namespace DAORework.Core.Saves;

/// <summary>
/// What settling a put-back that stopped may write over. No backup is taken first then, so a save the player has made
/// since it stopped is in none, and stays.
/// </summary>
/// <param name="Known">The hash of each file that is in a backup, by path, or null when that backup can't be read.</param>
/// <param name="StartedAtUtc">When the put-back started, for when it can't.</param>
public sealed record PutBackGuard(IReadOnlyDictionary<string, string>? Known, DateTimeOffset StartedAtUtc)
{
    public bool MayReplace(TodaysSaveFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return Known is null
            ? file.WrittenAtUtc <= StartedAtUtc
            : Known.TryGetValue(file.Path, out var known) && string.Equals(known, file.Sha256, StringComparison.OrdinalIgnoreCase);
    }
}
