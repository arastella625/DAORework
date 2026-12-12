using System.IO.Abstractions;
using System.Security.Cryptography;
using DAORework.Application.Abstractions;
using DAORework.Application.Common;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;
using DAORework.Infrastructure.Looks;
using DAORework.Infrastructure.Pictures;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace DAORework.Infrastructure.Mods;

/// <summary>
/// <i>Add a picture</i>'s copy (ADR-0049 §4): the picked file is read once, decoded under a look's limits, scaled to at
/// most <see cref="MaxEdge"/> and written as <c>pictures/{hash}.png</c> in the mod's Library folder. The name comes from
/// the copy itself, so the same picture added twice is kept once and a file already there is never written over.
/// </summary>
public sealed class SkiaModPictureImporter : IModPictureImporter
{
    /// <summary>The page shows a picture at most 480 wide, so a copy twice a screen's height is plenty, and stays small.</summary>
    public const int MaxEdge = 1920;

    private static readonly SKEncodedImageFormat[] _formats =
        [SKEncodedImageFormat.Png, SKEncodedImageFormat.Jpeg, SKEncodedImageFormat.Webp, SKEncodedImageFormat.Gif, SKEncodedImageFormat.Bmp];

    private readonly IFileSystem _fileSystem;
    private readonly string _root;

    public SkiaModPictureImporter(IFileSystem fileSystem, IOptions<DaoReworkOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _fileSystem = fileSystem;
        _root = options.Value.LibraryDirectory;
    }

    public async Task<Result<string>> ImportAsync(string modId, string sourcePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        if (_fileSystem.Path.GetFileName(modId) != modId || !_fileSystem.File.Exists(_fileSystem.Path.Combine(_root, modId + LibraryImporter.MetadataSuffix)))
        {
            return Result.Failure<string>(new Error(DiagnosticCodes.ModNotInLibrary, "This mod isn't in your Library any more."));
        }

        try
        {
            if (!_fileSystem.File.Exists(sourcePath) || _fileSystem.FileInfo.New(sourcePath).Length > SkiaBackgroundImageImporter.MaxBytes)
            {
                return Refused("it is missing, or over 50 MB");
            }

            var bytes = await _fileSystem.File.ReadAllBytesAsync(sourcePath, cancellationToken);
            var made = await Task.Run(() => Shrink(bytes), cancellationToken); // Decoding a big picture would hold up the window.
            return made.TryGetValue(out var png, out var error)
                ? Result.Success(await KeepAsync(modId, png, cancellationToken))
                : Result.Failure<string>(error);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Refused("it couldn't be read"); // The exception's message would name where it is (ADR-0049 §5).
        }
    }

    private static Result<byte[]> Shrink(byte[] bytes)
    {
        using var picture = SkiaPictures.Decode(bytes, _formats, out var refusal, out _);
        if (picture is null)
        {
            return Result.Failure<byte[]>(RefusedError(refusal == SkiaPictures.Refusal.TooManyPixels
                ? "it is over 100 million pixels"
                : "it isn't a PNG, JPEG, WebP, GIF or BMP picture DAORework can read"));
        }

        using var scaled = SkiaPictures.FitWithin(picture, MaxEdge);
        using var encoded = scaled.Encode(SKEncodedImageFormat.Png, 100);
        return encoded is null ? Result.Failure<byte[]>(RefusedError("it couldn't be made smaller")) : Result.Success(encoded.ToArray());
    }

    private async Task<string> KeepAsync(string modId, byte[] png, CancellationToken cancellationToken)
    {
        var relative = PictureOrder.Folder + Convert.ToHexStringLower(SHA256.HashData(png))[..16] + ".png";
        var path = _fileSystem.Path.Combine(_root, modId, relative.Replace('/', _fileSystem.Path.DirectorySeparatorChar));
        if (_fileSystem.File.Exists(path))
        {
            return relative; // The same picture, added before.
        }

        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.GetDirectoryName(path)!);
        var temp = $"{path}.{_fileSystem.Path.GetRandomFileName()}.tmp";
        try
        {
            await _fileSystem.File.WriteAllBytesAsync(temp, png, cancellationToken);
            _fileSystem.File.Move(temp, path);
        }
        finally
        {
            if (_fileSystem.File.Exists(temp))
            {
                _fileSystem.File.Delete(temp);
            }
        }

        return relative;
    }

    private static Error RefusedError(string reason) =>
        new(DiagnosticCodes.ModPictureUnreadable, $"That picture couldn't be added: {reason}.", "Try another picture. Your file is not changed.");

    private static Result<string> Refused(string reason) => Result.Failure<string>(RefusedError(reason));
}
