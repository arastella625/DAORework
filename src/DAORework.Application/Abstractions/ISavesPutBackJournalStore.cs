using DAORework.Core.Saves;

namespace DAORework.Application.Abstractions;

/// <summary>The note that a profile's put-back has started and not finished (ADR-0068 §3), kept beside its backups.</summary>
public interface ISavesPutBackJournalStore
{
    /// <summary>Writes the note, or returns false when there already is one, such as another window's.</summary>
    Task<bool> TryStartAsync(string profileName, SavesPutBackJournal journal, CancellationToken cancellationToken = default);

    /// <summary>The put-back that didn't finish, or null when there is none.</summary>
    Task<SavesPutBackJournal?> LoadAsync(string profileName, CancellationToken cancellationToken = default);

    Task DeleteAsync(string profileName, CancellationToken cancellationToken = default);
}
