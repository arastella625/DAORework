using DAORework.Application.Abstractions;
using DAORework.Core.Saves;

namespace DAORework.Application.Tests.Fakes;

internal sealed class InMemorySavesPutBackJournals : ISavesPutBackJournalStore
{
    public SavesPutBackJournal? Journal { get; set; }

    /// <summary>Gets or sets the profile whose note it is.</summary>
    public string ProfileName { get; set; } = "A";

    /// <summary>Gets or sets what goes wrong when the note is written or deleted, or null.</summary>
    public Exception? Fails { get; set; }

    public Task<bool> TryStartAsync(string profileName, SavesPutBackJournal journal, CancellationToken cancellationToken = default)
    {
        ThrowIfItFails();
        var started = Journal is null;
        Journal ??= journal;
        return Task.FromResult(started);
    }

    public Task<IReadOnlyList<SavesPutBackNote>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<SavesPutBackNote>>(Journal is null ? [] : [new SavesPutBackNote(ProfileName, Journal)]);

    public Task SetAsideAsync(string profileName, CancellationToken cancellationToken = default) => EndAsync(profileName, null, cancellationToken);

    public Task EndAsync(string profileName, string? undone, CancellationToken cancellationToken = default)
    {
        ThrowIfItFails();
        Journal = null;
        return Task.CompletedTask;
    }

    public Task<IReadOnlySet<string>> ListUndoneAsync(string profileName, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlySet<string>>(new HashSet<string>());

    private void ThrowIfItFails()
    {
        if (Fails is not null)
        {
            throw Fails;
        }
    }
}
