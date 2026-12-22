namespace DAORework.Core.Saves;

/// <summary>A profile's note of a put-back that didn't finish.</summary>
/// <param name="ProfileName">The profile it was started under, whose backups it names.</param>
/// <param name="Journal">What it says, or null when it can't be made out.</param>
public sealed record SavesPutBackNote(string ProfileName, SavesPutBackJournal? Journal);
