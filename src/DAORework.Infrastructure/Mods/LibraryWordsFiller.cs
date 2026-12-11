using System.IO.Abstractions;
using System.Text.Json;
using DAORework.Core.Mods.Library;
using DAORework.Infrastructure.Persistence;

namespace DAORework.Infrastructure.Mods;

/// <summary>
/// The description, author and pictures a mod came with (ADR-0049 §1, §3, §6), from the files it kept. A mod imported
/// now gets them before its <c>mod.json</c> is first written; one from before schema 4 gets them once, when it is next
/// read, and is saved again. Words are optional: a manifest or readme that can't be read, or is over 1 MB, gives none.
/// </summary>
internal sealed class LibraryWordsFiller(IFileSystem fileSystem, LibraryFileClassifier files)
{
    private const long MaxTextBytes = 1024 * 1024;

    /// <summary>The entry with its words and pictures found, saved to <paramref name="metadata"/> when they hadn't been yet.</summary>
    public async Task<LibraryEntry> FillAsync(LibraryEntry entry, string metadata, CancellationToken cancellationToken)
    {
        if (entry.Pictures is not null)
        {
            return entry;
        }

        var filled = await WithWordsAsync(entry, cancellationToken);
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

    /// <summary>The entry with its words and pictures, read from its Library folder.</summary>
    public async Task<LibraryEntry> WithWordsAsync(LibraryEntry entry, CancellationToken cancellationToken)
    {
        var mod = entry.Mod;
        AddInManifest? manifest = null;
        if (mod.Kind == ModKind.AddIn && await TextAsync(mod, "Manifest.xml", cancellationToken) is { } xml
            && AddInManifest.Parse(xml).TryGetValue(out var parsed, out _))
        {
            manifest = parsed;
        }

        var description = manifest?.Description
            ?? (ModWords.Readme(mod) is { } readme && await TextAsync(mod, readme, cancellationToken) is { } text ? ModWords.FirstParagraph(text) : null);
        return entry with { Description = description, Author = manifest?.Author, Pictures = ModWords.Pictures(mod) };
    }

    // Only a file the mod lists, inside its own folder, is read: a mod.json edited by hand reaches nothing else.
    private async Task<string?> TextAsync(LibraryMod mod, string relativePath, CancellationToken cancellationToken)
    {
        if (mod.Files.FirstOrDefault(f => f.RelativePath.Equals(relativePath, StringComparison.OrdinalIgnoreCase)) is not { } file)
        {
            return null;
        }

        try
        {
            var folder = fileSystem.Path.GetFullPath(files.LibraryPath(mod.Id, string.Empty)).TrimEnd(fileSystem.Path.DirectorySeparatorChar) + fileSystem.Path.DirectorySeparatorChar;
            var path = fileSystem.Path.GetFullPath(files.LibraryPath(mod.Id, file.RelativePath));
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
