using System.IO.Abstractions;
using DAORework.Core.Mods.Library;

namespace DAORework.Infrastructure.Mods;

/// <summary>
/// The readmes and pictures beside a <c>.dazip</c> in the download that wraps it (ADR-0049 §2), such as a Nexus zip's
/// screenshot. They are kept in the mod's Library folder under <see cref="Folder"/>, for its page only: they are not
/// among the mod's files, so they are never deployed or compared. Nothing else in the download is kept.
/// </summary>
internal sealed class DownloadExtras
{
    public const string Folder = "download/";

    private readonly ModSource _download;
    private readonly IReadOnlyList<string> _files;

    private DownloadExtras(ModSource download, IReadOnlyList<string> files)
    {
        _download = download;
        _files = files;
    }

    /// <summary>The readmes and pictures in <paramref name="download"/> beside <paramref name="dazip"/>; null when it has none.</summary>
    public static DownloadExtras? Of(ModSource download, string dazip)
    {
        var files = download.Files
            .Where(f => !f.Equals(dazip, StringComparison.OrdinalIgnoreCase) && (ModWords.IsPicture(f) || ModWords.IsReadme(f)))
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return files.Count == 0 ? null : new DownloadExtras(download, files);
    }

    /// <summary>
    /// Copies the extras into <paramref name="staging"/>, the mod's folder before it is moved into place, and returns
    /// their Library-relative paths. One that would land on a file of the mod's own is left out.
    /// </summary>
    public async Task<IReadOnlyList<string>> CopyAsync(IFileSystem fileSystem, string staging, IReadOnlyList<LibraryModFile> modFiles, CancellationToken cancellationToken)
    {
        var kept = new List<string>();
        foreach (var file in _files)
        {
            var relative = Folder + file;
            if (modFiles.Any(f => f.RelativePath.Equals(relative, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var target = fileSystem.Path.Combine(staging, relative.Replace('/', fileSystem.Path.DirectorySeparatorChar));
            fileSystem.Directory.CreateDirectory(fileSystem.Path.GetDirectoryName(target)!);
            await using (var input = _download.Open(file))
            await using (var output = fileSystem.File.Create(target))
            {
                await input.CopyToAsync(output, cancellationToken);
            }

            kept.Add(relative);
        }

        return kept;
    }
}
