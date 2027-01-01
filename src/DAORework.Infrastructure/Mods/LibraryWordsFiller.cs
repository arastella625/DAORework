using System.IO.Abstractions;
using System.Text.Json;
using DAORework.Core.Mods.Library;
using DAORework.Infrastructure.Persistence;

namespace DAORework.Infrastructure.Mods;

/// <summary>
/// The description, author and pictures a mod came with (ADR-0049 §1, §3, §6), from the files it kept. A mod imported
/// now gets them before its <c>mod.json</c> is first written; one from before schema 4 gets them once, when it is next
/// read, and is saved again. Words are optional: a manifest or readme that can't be read, or is over 1 MB, gives none.
/// Pictures found before #356 may name a texture saved as a picture: it is left out each time they are read, and the
/// next change to the pictures saves the list without it. A description saved before install notes were passed over is
/// found again the same way.
/// </summary>
internal sealed class LibraryWordsFiller(IFileSystem fileSystem, LibraryFileClassifier files)
{
    /// <summary>How big a manifest or readme may be before its words are not read.</summary>
    public const long MaxTextBytes = 1024 * 1024;

    /// <summary>The entry with its words and pictures found, saved to <paramref name="metadata"/> when they hadn't been yet.</summary>
    public async Task<LibraryEntry> FillAsync(LibraryEntry entry, string metadata, CancellationToken cancellationToken)
    {
        if (entry.Pictures is not null)
        {
            var description = entry.Description is { } saved && ModWords.IsInstallNote(saved)
                ? (await WithWordsAsync(entry, [], cancellationToken)).Description
                : entry.Description;
            return entry with { Description = description, Pictures = [.. entry.Pictures.Where(ModWords.IsPicture)] };
        }

        var filled = await WithWordsAsync(entry, [], cancellationToken);
        try
        {
            await AtomicWrite.TextAsync(fileSystem, metadata, JsonSerializer.Serialize(filled, JsonDefaults.Options), cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Saving them only saves looking again: a mod.json that can't be written now still lists, and is tried next time.
        }

        return filled;
    }

    /// <summary>
    /// The entry with its words and pictures, read from its Library folder. <paramref name="extras"/> are the download's
    /// readmes and pictures kept beside the mod (<see cref="DownloadExtras"/>): their pictures follow the mod's own, and
    /// their readme gives the description when the mod has none of its own.
    /// </summary>
    public async Task<LibraryEntry> WithWordsAsync(LibraryEntry entry, IReadOnlyList<string> extras, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(extras);
        var mod = entry.Mod;
        AddInManifest? manifest = null;
        if (mod.Kind == ModKind.AddIn && await TextAsync(mod, "Manifest.xml", [], cancellationToken) is { } xml
            && AddInManifest.Parse(xml).TryGetValue(out var parsed, out _))
        {
            manifest = parsed;
        }

        var description = manifest?.Description
            ?? await FirstParagraphAsync(mod, ModWords.Readme(mod), extras, cancellationToken)
            ?? await FirstParagraphAsync(mod, ModWords.Readme(extras), extras, cancellationToken);
        return entry with { Description = description, Author = manifest?.Author, Pictures = [.. ModWords.Pictures(mod), .. extras.Where(ModWords.IsPicture)] };
    }

    private async Task<string?> FirstParagraphAsync(LibraryMod mod, string? readme, IReadOnlyList<string> extras, CancellationToken cancellationToken) =>
        readme is not null && await TextAsync(mod, readme, extras, cancellationToken) is { } text ? ModWords.FirstParagraph(text) : null;

    // Only a file the mod lists, or an extra just kept beside it, inside its own folder, is read: a mod.json edited by
    // hand reaches nothing else.
    private async Task<string?> TextAsync(LibraryMod mod, string relativePath, IReadOnlyList<string> extras, CancellationToken cancellationToken)
    {
        var known = mod.Files.Select(f => f.RelativePath).Concat(extras)
            .FirstOrDefault(p => p.Equals(relativePath, StringComparison.OrdinalIgnoreCase));
        if (known is null)
        {
            return null;
        }

        try
        {
            var folder = fileSystem.Path.GetFullPath(files.LibraryPath(mod.Id, string.Empty)).TrimEnd(fileSystem.Path.DirectorySeparatorChar) + fileSystem.Path.DirectorySeparatorChar;
            var path = fileSystem.Path.GetFullPath(files.LibraryPath(mod.Id, known));
            return path.StartsWith(folder, StringComparison.OrdinalIgnoreCase) && fileSystem.File.Exists(path) && fileSystem.FileInfo.New(path).Length <= MaxTextBytes
                ? await fileSystem.File.ReadAllTextAsync(path, cancellationToken)
                : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null; // Words are optional (ADR-0049 §3); the mod still shows, with its pictures.
        }
    }
}
