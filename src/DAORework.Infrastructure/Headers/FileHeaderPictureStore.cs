using System.IO.Abstractions;
using DAORework.Application.Abstractions;
using DAORework.Application.Common;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Headers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DAORework.Infrastructure.Headers;

/// <summary>
/// Keeps the header's picture as <c>header\picture</c> in the app-data folder, byte for byte as it was chosen, and reads
/// it with <see cref="HeaderPictureReader"/> each time. Writes are atomic. Neither the log nor a message names the file.
/// </summary>
public sealed class FileHeaderPictureStore(IFileSystem fileSystem, IOptions<DaoReworkOptions> options, ILogger<FileHeaderPictureStore> logger)
    : IHeaderPictureStore
{
    private readonly string _copy = options.Value.HeaderPictureFile;

    public async Task<Result<HeaderPicture>> KeepAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        const string whatToDo = "Make sure it's still there and no other program has it open, then choose it again.";
        return (await ReadAsync(sourcePath, "That file couldn't be opened.", whatToDo, cancellationToken)).TryGetValue(out var bytes, out var error)
            ? await KeepAsync(bytes, cancellationToken)
            : Result.Failure<HeaderPicture>(error);
    }

    public async Task<Result<HeaderPicture>> KeepAsync(ReadOnlyMemory<byte> picture, CancellationToken cancellationToken = default)
    {
        var read = HeaderPictureReader.Read(picture);
        if (read.IsSuccess)
        {
            await WriteAsync(_copy, picture, cancellationToken);
        }

        return read;
    }

    public async Task<Result<HeaderPicture>> LoadAsync(CancellationToken cancellationToken = default) =>
        (await ReadAsync(_copy, "Your header's picture couldn't be opened.", "Choose it again.", cancellationToken)).TryGetValue(out var bytes, out var error)
            ? HeaderPictureReader.Read(bytes)
            : Result.Failure<HeaderPicture>(error);

    public async Task<Result> SaveCopyAsync(ReadOnlyMemory<byte> picture, string path, CancellationToken cancellationToken = default)
    {
        try
        {
            await WriteAsync(path, picture, cancellationToken);
            return Result.Success();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogRefusal("saved", exception);
            return Result.Failure(new Error(DiagnosticCodes.HeaderStarterNotSaved, "The picture couldn't be saved there.", "Choose another folder, such as Documents."));
        }
    }

    private async Task<Result<ReadOnlyMemory<byte>>> ReadAsync(string path, string message, string recommendation, CancellationToken cancellationToken)
    {
        try
        {
            // One byte past the limit is enough for the reader to refuse it, however large the file is.
            await using var file = fileSystem.File.OpenRead(path);
            var bytes = new byte[HeaderPicture.MaxBytes + 1];
            var length = await file.ReadAtLeastAsync(bytes, bytes.Length, throwOnEndOfStream: false, cancellationToken);
            return Result.Success<ReadOnlyMemory<byte>>(bytes.AsMemory(0, length));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogRefusal("read", exception);
            return Result.Failure<ReadOnlyMemory<byte>>(new Error(DiagnosticCodes.HeaderPictureUnreadable, message, recommendation));
        }
    }

    private async Task WriteAsync(string path, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken)
    {
        fileSystem.Directory.CreateDirectory(fileSystem.Path.GetDirectoryName(path)!); // A file's full path always has a folder.
        var temp = $"{path}.{fileSystem.Path.GetRandomFileName()}.tmp";
        try
        {
            await fileSystem.File.WriteAllBytesAsync(temp, bytes.ToArray(), cancellationToken);
            fileSystem.File.Move(temp, path, overwrite: true);
        }
        finally
        {
            if (fileSystem.File.Exists(temp))
            {
                fileSystem.File.Delete(temp);
            }
        }
    }

    // The exception's own text has the path in it, and a support bundle carries the log (ADR-0065, Consequences).
    private void LogRefusal(string what, Exception exception) =>
        logger.LogWarning("The header's picture couldn't be {What}: {Kind}.", what, exception.GetType().Name);
}
