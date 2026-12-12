using System.IO.Abstractions;
using System.Text.Json;
using DAORework.Application.Abstractions;
using DAORework.Application.Common;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;
using DAORework.Infrastructure.Persistence;
using Microsoft.Extensions.Options;

namespace DAORework.Infrastructure.Mods;

/// <summary>
/// A mod's list of pictures in its <c>mod.json</c> (ADR-0049 §6). Reading goes through the Library's own reading, so an
/// entry from before schema 4 has its pictures found first; saving changes the list and nothing else, atomically.
/// </summary>
public sealed class LibraryPictures : ILibraryPictures
{
    private readonly IFileSystem _fileSystem;
    private readonly string _root;
    private readonly LibraryImporter _library;

    public LibraryPictures(IFileSystem fileSystem, IOptions<DaoReworkOptions> options, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(options);
        _fileSystem = fileSystem;
        _root = options.Value.LibraryDirectory;
        _library = new LibraryImporter(fileSystem, _root, clock);
    }

    public async Task<Result<LibraryEntry>> ReadAsync(string modId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modId);
        try
        {
            return _fileSystem.Path.GetFileName(modId) == modId && await _library.ReadAsync(Metadata(modId), cancellationToken) is { } entry
                ? Result.Success(entry)
                : NotInLibrary();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return Result.Failure<LibraryEntry>(new Error(DiagnosticCodes.ModPictureUnreadable, "This mod's list of pictures couldn't be read.", "Nothing changed. Try again."));
        }
    }

    public async Task<Result<LibraryEntry>> SaveAsync(string modId, IReadOnlyList<string> pictures, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pictures);
        if (!(await ReadAsync(modId, cancellationToken)).TryGetValue(out var entry, out var error))
        {
            return Result.Failure<LibraryEntry>(error);
        }

        var saved = entry with { Pictures = pictures };
        try
        {
            await AtomicWrite.TextAsync(_fileSystem, Metadata(modId), JsonSerializer.Serialize(saved, JsonDefaults.Options), cancellationToken);
            return Result.Success(saved);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Result.Failure<LibraryEntry>(new Error(DiagnosticCodes.ModPictureUnreadable, "This mod's list of pictures couldn't be saved.", "Nothing changed. Try again."));
        }
    }

    private string Metadata(string modId) => _fileSystem.Path.Combine(_root, modId + LibraryImporter.MetadataSuffix);

    private static Result<LibraryEntry> NotInLibrary() =>
        Result.Failure<LibraryEntry>(new Error(DiagnosticCodes.ModNotInLibrary, "This mod isn't in your Library any more."));
}
