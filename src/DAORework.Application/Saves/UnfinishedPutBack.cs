using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>A put-back that stopped and stands in the way of a saves folder (ADR-0068 §3).</summary>
/// <param name="ProfileName">The profile it was started under, whose backups it uses: another one can share the folder.</param>
/// <param name="Journal">What its note says, or null when the note can't be made out.</param>
/// <param name="IsElsewhere">Whether it was writing another folder than the one the profile leads to now.</param>
public sealed record UnfinishedPutBack(string ProfileName, SavesPutBackJournal? Journal, bool IsElsewhere = false)
{
    /// <summary>Gets a value indicating whether it can be finished or taken back. When it can't, the saves can only be kept as they are.</summary>
    public bool CanSettle => Journal is not null && !IsElsewhere;
}
