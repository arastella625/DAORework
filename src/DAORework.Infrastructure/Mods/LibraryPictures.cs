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
/// entry from before schema 4 has its pictures found first, and one from a newer build is refused, never written over.
/// Changes run one at a time, each from the list saved at that moment, and change nothing else in the file.
/// </summary>
public sealed class LibraryPictures : ILibraryPictures, IDisposable
{
    private readonly IFileSystem _fileSystem;
    private readonly string _root;
    private readonly LibraryImporter _library;
    private readonly SemaphoreSlim _oneAtATime = new(1, 1);

    public LibraryPictures(IFileSystem fileSystem, IOptions<DaoReworkOptions> options, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(options);
        _fileSystem = fileSystem;
        _root = options.Value.LibraryDirectory;
        _library = new LibraryImporter(fileSystem, _root, clock);
    }

    /// <summary>
    /// Whether <paramref name="modId"/> names a folder of its own in the Library: one plain name, not <c>.</c> or <c>..</c>,
    /// with no separator, no <c>:</c> (a Windows stream name) and no trailing dot or space (which Windows drops).
    /// </summary>
    public static bool IsModId(IFileSystem fileSystem, string modId)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        return !string.IsNullOrWhiteSpace(modId) && modId is not ("." or "..")
            && modId.IndexOfAny(['/', '\\', ':']) < 0
            && modId.IndexOfAny(fileSystem.Path.GetInvalidFileNameChars()) < 0
            && modId.TrimEnd('.', ' ') == modId;
    }

    public async Task<Result<LibraryEntry>> ChangeAsync(string modId, Func<IReadOnlyList<string>, IReadOnlyList<string>?> reorder, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modId);
        ArgumentNullException.ThrowIfNull(reorder);
        await _oneAtATime.WaitAsync(cancellationToken);
        try
        {
            if (!IsModId(_fileSystem, modId) || await _library.ReadAsync(Metadata(modId), cancellationToken) is not { } entry)
            {
                return Result.Failure<LibraryEntry>(new Error(DiagnosticCodes.ModNotInLibrary, "This mod isn't in your Library any more."));
            }

            var pictures = entry.Pictures ?? [];
            if (reorder(pictures) is not { } changed || changed.SequenceEqual(pictures))
            {
                return Result.Success(entry);
            }

            var saved = entry with { Pictures = changed };
            await AtomicWrite.TextAsync(_fileSystem, Metadata(modId), JsonSerializer.Serialize(saved, JsonDefaults.Options), cancellationToken);
            return Result.Success(saved);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return Result.Failure<LibraryEntry>(new Error(DiagnosticCodes.ModPictureUnreadable, "This mod's list of pictures couldn't be changed.", "Nothing changed. Try again."));
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    public void Dispose() => _oneAtATime.Dispose();

    private string Metadata(string modId) => _fileSystem.Path.Combine(_root, modId + LibraryImporter.MetadataSuffix);
}
