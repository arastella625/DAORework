using System.IO.Abstractions;
using System.Text.Json;
using DAORework.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;

namespace DAORework.Infrastructure.Mods;

/// <summary>
/// Which real folder each link led to last, as <c>folder-links/{documentsKey of the link}.json</c> (ADR-0012, amended): what
/// tells that a folder was moved and its link changed or removed. Losing one loses only that, so a failure is logged and no more.
/// </summary>
internal sealed class RememberedLinks(IFileSystem fileSystem, string root, ILogger logger)
{
    public bool Has(string link) => fileSystem.File.Exists(PathFor(link));

    public string? FolderOf(string link)
    {
        if (!Has(link))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<Remembered>(fileSystem.File.ReadAllText(PathFor(link)), JsonDefaults.Options)?.Folder;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogWarning(exception, "Couldn't read where the link {Link} led before.", link);
            return null;
        }
    }

    public void Remember(string link, string folder)
    {
        var path = PathFor(link);
        try
        {
            fileSystem.Directory.CreateDirectory(root);
            fileSystem.File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(new Remembered(folder), JsonDefaults.Options));
            fileSystem.File.Move(path + ".tmp", path, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Couldn't remember where the link {Link} leads.", link);
        }
    }

    public void Forget(string link)
    {
        try
        {
            fileSystem.File.Delete(PathFor(link));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Couldn't forget where the link {Link} led.", link);
        }
    }

    private string PathFor(string link) => fileSystem.Path.Combine(root, link + ".json");

    private sealed record Remembered(string Folder)
    {
        public int SchemaVersion { get; init; } = 1;
    }
}
