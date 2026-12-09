using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Mods.Library;

namespace DAORework.Infrastructure.Mods;

/// <summary>
/// The Library, read once for each open reading (ADR-0059): <see cref="ListAsync"/> inside a reading returns the list the
/// reading first read, and outside one reads the Library each time. A reading belongs to the flow that opened it, so work
/// running beside it is never handed its list, and once it ends it hands out nothing. Adding to the Library through here
/// forgets the list, so the next read sees what was added.
/// </summary>
public sealed class SharedLibraryReading : IModLibrary, ILibraryReading
{
    private readonly AsyncLocal<Reading?> _current = new();
    private readonly IModLibrary _library;

    public SharedLibraryReading(IModLibrary library)
    {
        _library = library;
    }

    /// <inheritdoc/>
    public IDisposable Begin()
    {
        if (_current.Value is { Ended: false })
        {
            return Reading.AlreadyOpen;
        }

        var reading = new Reading(this);
        _current.Value = reading;
        return reading;
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<LibraryEntry>> ListAsync(CancellationToken cancellationToken = default)
    {
        if (_current.Value is not { Ended: false } reading)
        {
            return await _library.ListAsync(cancellationToken);
        }

        // Kept only once read in full: a read that failed or was cancelled leaves the next caller to try again.
        return reading.Entries ??= await _library.ListAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<Result<LibraryImport>> ImportAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _library.ImportAsync(sourcePath, cancellationToken);
        }
        finally
        {
            Forget();
        }
    }

    /// <inheritdoc/>
    public Task<Result<string>> ReadTextAsync(string modId, string relativePath, CancellationToken cancellationToken = default) =>
        _library.ReadTextAsync(modId, relativePath, cancellationToken);

    /// <inheritdoc/>
    public async Task<Result<LibraryModFile>> StoreCombinedAsync(string fileName, string text, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _library.StoreCombinedAsync(fileName, text, cancellationToken);
        }
        finally
        {
            Forget();
        }
    }

    private void Forget()
    {
        if (_current.Value is { } reading)
        {
            reading.Entries = null;
        }
    }

    /// <summary>One open reading, and what it has read so far.</summary>
    private sealed class Reading : IDisposable
    {
        private readonly SharedLibraryReading? _owner;

        public Reading(SharedLibraryReading? owner)
        {
            _owner = owner;
        }

        /// <summary>Gets what a reading opened inside another returns: the outer one decides when the reading ends.</summary>
        public static Reading AlreadyOpen { get; } = new(null);

        public bool Ended { get; private set; }

        public IReadOnlyList<LibraryEntry>? Entries { get; set; }

        public void Dispose()
        {
            if (_owner is null || Ended)
            {
                return;
            }

            Ended = true;
            Entries = null;
            if (ReferenceEquals(_owner._current.Value, this))
            {
                _owner._current.Value = null;
            }
        }
    }
}
