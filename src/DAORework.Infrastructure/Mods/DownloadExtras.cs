using System.IO.Abstractions;
using DAORework.Core.Mods.Library;
using DAORework.Infrastructure.Looks;
using SharpCompress.Common;

namespace DAORework.Infrastructure.Mods;

/// <summary>
/// The readmes and pictures beside a <c>.dazip</c> in the download that wraps it (ADR-0049 §2), such as a Nexus zip's
/// screenshot, from every layer of wrapping, the outermost first. They are kept in the mod's Library folder under
/// <see cref="Folder"/>, for its page only: they are not among the mod's files, so they are never deployed or compared.
/// Nothing else in the download is kept. They are only for the page, so one that can't be copied is left out and the
/// mod is still added.
/// </summary>
internal sealed class DownloadExtras
{
    public const string Folder = "download/";

    /// <summary>Far more than a page shows: a download with more is a folder of textures, not screenshots.</summary>
    public const int MaxKept = 50;

    private readonly IReadOnlyList<Layer> _layers;

    private DownloadExtras(IReadOnlyList<Layer> layers) => _layers = layers;

    /// <summary>
    /// The readmes and pictures in <paramref name="download"/> beside <paramref name="dazip"/>, after those of the
    /// layers around it (<paramref name="outer"/>); null when no layer has any.
    /// </summary>
    public static DownloadExtras? Of(ModSource download, string dazip, DownloadExtras? outer)
    {
        var files = download.Files
            .Where(f => !f.Equals(dazip, StringComparison.OrdinalIgnoreCase) && (ModWords.IsPicture(f) || ModWords.IsReadme(f)) && WindowsFileNames.AreKept(f))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        Layer[] layers = [.. outer?._layers ?? [], .. files.Count > 0 ? [new Layer(download, files)] : Array.Empty<Layer>()];
        return layers.Length == 0 ? null : new DownloadExtras(layers);
    }

    /// <summary>
    /// Copies the extras into <paramref name="staging"/>, the mod's folder before it is moved into place, and returns
    /// their Library-relative paths. Each layer is read once, front to back, so a solid <c>.7z</c> is decompressed once.
    /// </summary>
    public async Task<IReadOnlyList<string>> CopyAsync(IFileSystem fileSystem, string staging, IReadOnlyList<LibraryModFile> modFiles, CancellationToken cancellationToken)
    {
        var kept = new List<string>();
        foreach (var layer in _layers)
        {
            var fromLayer = new List<string>();
            try
            {
                await layer.Download.CopyEachAsync(
                    async (file, input) =>
                    {
                        if (kept.Count + fromLayer.Count < MaxKept && layer.Files.Contains(file)
                            && await TryKeepAsync(fileSystem, staging, Folder + file, input, modFiles, cancellationToken))
                        {
                            fromLayer.Add(Folder + file);
                        }
                    },
                    cancellationToken);
            }
            catch (Exception exception) when (IsUnreadable(exception))
            {
                // A download that breaks part way keeps the extras copied before.
            }

            kept.AddRange(fromLayer.Order(StringComparer.OrdinalIgnoreCase));
        }

        return kept;
    }

    // Never over a file already there: the mod's own, maybe under another name Windows gives the same file (a folder
    // with a trailing dot), or an outer layer's extra of the same name.
    private static async Task<bool> TryKeepAsync(IFileSystem fileSystem, string staging, string relative, Stream input, IReadOnlyList<LibraryModFile> modFiles, CancellationToken cancellationToken)
    {
        if (modFiles.Any(f => f.RelativePath.Equals(relative, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        var target = fileSystem.Path.Combine(staging, relative.Replace('/', fileSystem.Path.DirectorySeparatorChar));
        var created = false;
        try
        {
            fileSystem.Directory.CreateDirectory(fileSystem.Path.GetDirectoryName(target)!);
            bool fits;
            await using (var output = fileSystem.FileStream.New(target, FileMode.CreateNew, FileAccess.Write))
            {
                created = true;
                fits = await BoundedStreamCopy.CopyAsync(input, output, MaxBytes(relative), cancellationToken);
            }

            if (!fits)
            {
                fileSystem.File.Delete(target);
            }

            return fits;
        }
        catch (Exception exception) when (IsUnreadable(exception))
        {
            if (created && fileSystem.File.Exists(target))
            {
                fileSystem.File.Delete(target);
            }

            return false;
        }
    }

    // A picture is never shown past the look's limit, nor a readme read past the words' (ADR-0049 §3, §5).
    private static long MaxBytes(string relative) =>
        ModWords.IsPicture(relative) ? SkiaBackgroundImageImporter.MaxBytes : LibraryWordsFiller.MaxTextBytes;

    private static bool IsUnreadable(Exception exception) =>
        exception is IOException or InvalidDataException or UnauthorizedAccessException or NotSupportedException or SharpCompressException;

    private sealed record Layer(ModSource Download, HashSet<string> Files);
}
