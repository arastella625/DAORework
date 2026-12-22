using System.IO.Abstractions;
using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Saves;
using DAORework.Infrastructure.Mods;

namespace DAORework.Infrastructure.Saves;

/// <summary>
/// Puts saves in the saves folder (ADR-0068 §1, §3). Each goes to a new file beside its place, is checked against the
/// bytes in the backup, and only then moves over the old one, so a bad write leaves the old save where it was.
/// </summary>
public sealed class SavesFolderWriter(IFileSystem fileSystem) : ISavesFolderWriter
{
    public Task<Result> WriteAsync(string characters, PutBackFile file, Func<Stream> open, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(open);
        return GuardedAsync(characters, file.Path, async path =>
        {
            var now = await HashAsync(path, cancellationToken);
            if (now is not null && FileHashes.Same(now, file.Sha256))
            {
                return Result.Success();
            }

            if (!string.Equals(now, file.ReplacesSha256, StringComparison.OrdinalIgnoreCase))
            {
                return ChangedSince(file.Path);
            }

            fileSystem.Directory.CreateDirectory(fileSystem.Path.GetDirectoryName(path)!); // Below Characters, so it has one.
            return await ReplaceAsync(path, file, open, cancellationToken);
        });
    }

    public Task<Result> RemoveAsync(string characters, PutBackRemoval file, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);
        return GuardedAsync(characters, file.Path, async path =>
        {
            var now = await HashAsync(path, cancellationToken);
            if (now is not null && !FileHashes.Same(now, file.Sha256))
            {
                return ChangedSince(file.Path);
            }

            DeleteIfThere(path);
            Prune(characters, path);
            return Result.Success();
        });
    }

    public Result RemoveLeftovers(string characters, IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        foreach (var relative in paths)
        {
            try
            {
                var path = DocumentsPaths.Resolve(fileSystem, characters, relative);
                if (LinkOnTheWay(characters, path) is null)
                {
                    DeleteIfThere(path + SaveBackupEntryRules.UnfinishedSuffix);
                    Prune(characters, path);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return Failed(relative, exception);
            }
        }

        return Result.Success();
    }

    private static Result Failed(string relative, Exception exception) =>
        Result.Failure(new Error(DiagnosticCodes.SavePutBackFailed, $"{relative} couldn't be written.") { Cause = exception.Message });

    private static Result ChangedSince(string relative) =>
        Result.Failure(new Error(DiagnosticCodes.SavePutBackChanged, $"{relative} was saved again meanwhile, so it was left as it is."));

    private async Task<Result> GuardedAsync(string characters, string relative, Func<string, Task<Result>> step)
    {
        try
        {
            var path = DocumentsPaths.Resolve(fileSystem, characters, relative);
            return LinkOnTheWay(characters, path) is { } link
                ? Result.Failure(new Error(DiagnosticCodes.SavePutBackFailed, $"The folder {link} in your saves leads somewhere else, so nothing is written there."))
                : await step(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return Failed(relative, exception);
        }
    }

    private async Task<Result> ReplaceAsync(string path, PutBackFile file, Func<Stream> open, CancellationToken cancellationToken)
    {
        var temp = path + SaveBackupEntryRules.UnfinishedSuffix;
        DeleteIfThere(temp);
        try
        {
            await using (var input = open())
            await using (var output = fileSystem.FileStream.New(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await BoundedCopy.ToAsync(input, output, file.Entry.SizeBytes, cancellationToken);
            }

            if (!string.Equals(await HashAsync(temp, cancellationToken), file.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                return Result.Failure(new Error(DiagnosticCodes.SavePutBackFailed, $"{file.Path} didn't arrive whole, so the save that was there stays."));
            }

            // Its own time, as a save put back isn't a new one: Saves counts the ones newer than the last backup.
            fileSystem.File.SetCreationTimeUtc(temp, file.Entry.WrittenAtUtc.UtcDateTime);
            fileSystem.File.SetLastWriteTimeUtc(temp, file.Entry.WrittenAtUtc.UtcDateTime);
            fileSystem.File.Move(temp, path, overwrite: file.ReplacesSha256 is not null);
            return Result.Success();
        }
        finally
        {
            DeleteIfThere(temp);
        }
    }

    // LinkTarget, not the reparse-point attribute: OneDrive's own folders have that and are no links.
    private string? LinkOnTheWay(string characters, string path)
    {
        var root = fileSystem.Path.GetFullPath(characters);
        for (var folder = fileSystem.Path.GetDirectoryName(path); folder?.Length > root.Length; folder = fileSystem.Path.GetDirectoryName(folder))
        {
            if (fileSystem.DirectoryInfo.New(folder) is { Exists: true, LinkTarget: not null })
            {
                return fileSystem.Path.GetRelativePath(root, folder);
            }
        }

        return null;
    }

    private void Prune(string characters, string path) => EmptyFolders.PruneUpFrom(fileSystem, characters, fileSystem.Path.GetDirectoryName(path)!); // Below Characters, so it has one.

    private async Task<string?> HashAsync(string path, CancellationToken cancellationToken) =>
        fileSystem.File.Exists(path) ? await FileHashes.ComputeAsync(fileSystem, path, cancellationToken) : null;

    private void DeleteIfThere(string path)
    {
        if (fileSystem.File.Exists(path))
        {
            fileSystem.File.Delete(path);
        }
    }
}
