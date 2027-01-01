using DAORework.Core.Saves;

namespace DAORework.Application.Abstractions;

/// <summary>The note that a profile's put-back has started and not finished (ADR-0068 §3), kept beside its backups.</summary>
public interface ISavesPutBackJournalStore
{
    /// <summary>Writes the note, or returns false when there already is one, such as another window's.</summary>
    Task<bool> TryStartAsync(string profileName, SavesPutBackJournal journal, CancellationToken cancellationToken = default);

    /// <summary>Every profile's note of a put-back that didn't finish. One that can't be made out is there too, and says nothing more.</summary>
    Task<IReadOnlyList<SavesPutBackNote>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Ends the note, as every save is in place.</summary>
    /// <param name="profileName">The profile.</param>
    /// <param name="undone">When the saves from before a put-back were put back, the backup taken before it: noted in the same step.</param>
    /// <param name="cancellationToken">Stops it.</param>
    Task EndAsync(string profileName, string? undone, CancellationToken cancellationToken = default);

    /// <summary>The put-backs of a profile that were undone, each by the backup taken before it.</summary>
    Task<IReadOnlySet<string>> ListUndoneAsync(string profileName, CancellationToken cancellationToken = default);

    /// <summary>Moves the note out of the way, kept under another name, so it no longer counts.</summary>
    Task SetAsideAsync(string profileName, CancellationToken cancellationToken = default);
}
