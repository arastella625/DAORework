using DAORework.Application.Saves;

namespace DAORework.App.ViewModels;

/// <summary>A put-back that stopped and can be neither finished nor taken back (ADR-0068, amended), as Saves shows it.</summary>
/// <param name="Words">What that means for the player's saves.</param>
/// <param name="BackedUp">When the newest backup from before a put-back was made, or null when there is none.</param>
/// <param name="BackupIsUnder">The profile whose list that backup is in, when it isn't this one's.</param>
/// <param name="Details">Its files and folder, under <i>Show details</i>.</param>
public sealed record SavesStuck(string Words, DateTimeOffset? BackedUp, string? BackupIsUnder, IReadOnlyList<string> Details)
{
    /// <returns>Null when there is none, or it can be settled.</returns>
    public static SavesStuck? Of(SavesPutBacks putBacks, string profile)
    {
        ArgumentNullException.ThrowIfNull(putBacks);
        if (putBacks.Unfinished is not { CanSettle: false } unfinished)
        {
            return null;
        }

        var details = new List<string> { $"Started under the profile: {unfinished.ProfileName}" };
        if (unfinished.Journal is { } journal)
        {
            details.Add($"It was writing: {journal.SavesFolder}");
        }

        if (putBacks.NewestBefore is { } before)
        {
            details.Add($"Backup from before: {before.Path}");
        }

        return new SavesStuck(
            unfinished.Journal is null
                ? "DAORework can't tell how far it got, so your saves may be a mix of old and new."
                : "It was in another folder than the one your saves are in now. To finish it, choose that documents folder again in Settings.",
            putBacks.NewestBefore?.CreatedAtUtc,
            putBacks.NewestBefore is null || unfinished.ProfileName.Equals(profile, StringComparison.OrdinalIgnoreCase) ? null : unfinished.ProfileName,
            details);
    }
}
