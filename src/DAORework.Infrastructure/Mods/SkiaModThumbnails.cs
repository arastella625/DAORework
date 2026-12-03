using System.IO.Abstractions;
using System.Security.Cryptography;
using System.Text;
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
/// A mod's pictures are untrusted (ADR-0018), so each is decoded here, under a look's limits (50 MB, 100 million pixels),
/// and only a small PNG is kept, in a cache keyed by the mod and the picture (ADR-0049 §5). A library mod never changes,
/// so a thumbnail is made once. Only a picture inside the mod's own Library folder is ever read.
/// </summary>
public sealed class SkiaModThumbnails : IModThumbnails
{
    public const int MaxEdge = 480;

    private static readonly SKEncodedImageFormat[] _formats =
        [SKEncodedImageFormat.Png, SKEncodedImageFormat.Jpeg, SKEncodedImageFormat.Webp, SKEncodedImageFormat.Gif, SKEncodedImageFormat.Bmp];

    private readonly IFileSystem _fileSystem;
    private readonly string _library;
    private readonly string _cache;

    public SkiaModThumbnails(IFileSystem fileSystem, IOptions<DaoReworkOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _fileSystem = fileSystem;
        _library = fileSystem.Path.GetFullPath(options.Value.LibraryDirectory);
        _cache = options.Value.ThumbnailsDirectory;
    }

    public async Task<Result<byte[]>> ReadAsync(string modId, string relativePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modId);
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        if (Source(modId, relativePath) is not { } source)
        {
            return Refused("it is not a picture inside the mod's folder");
        }

        var cached = _fileSystem.Path.Combine(_cache, Key(modId, relativePath) + ".png");
        try
        {
            if (_fileSystem.File.Exists(cached) && await _fileSystem.File.ReadAllBytesAsync(cached, cancellationToken) is { } kept && IsPng(kept))
            {
                return Result.Success(kept);
            }

            if (!_fileSystem.File.Exists(source) || _fileSystem.FileInfo.New(source).Length > SkiaBackgroundImageImporter.MaxBytes)
            {
                return Refused("it is missing, or over 50 MB");
            }

            var bytes = await _fileSystem.File.ReadAllBytesAsync(source, cancellationToken);
            using var picture = SkiaPictures.Decode(bytes, _formats, out var refusal, out _);
            if (picture is null)
            {
                return Refused(refusal == SkiaPictures.Refusal.TooManyPixels ? "it is over 100 million pixels" : "it isn't a picture DAORework can read");
            }

            using var small = SkiaPictures.FitWithin(picture, MaxEdge);
            using var encoded = small.Encode(SKEncodedImageFormat.Png, 100);
            var png = encoded.ToArray();
            await SaveAsync(cached, png, cancellationToken);
            return Result.Success(png);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Refused("it couldn't be read"); // The exception's message would name where it is.
        }
    }

    // The path a mod.json names, only when it is a picture and stays inside the mod's folder.
    private string? Source(string modId, string relativePath)
    {
        if (!ModWords.IsPicture(relativePath))
        {
            return null;
        }

        var folder = _fileSystem.Path.GetFullPath(_fileSystem.Path.Combine(_library, modId)) + _fileSystem.Path.DirectorySeparatorChar;
        var path = _fileSystem.Path.GetFullPath(_fileSystem.Path.Combine(folder, relativePath.Replace('/', _fileSystem.Path.DirectorySeparatorChar)));
        return folder.StartsWith(_library + _fileSystem.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            && path.StartsWith(folder, StringComparison.OrdinalIgnoreCase) ? path : null;
    }

    // A damaged copy in the cache is made again rather than handed to the window.
    private static bool IsPng(byte[] bytes)
    {
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data);
        return codec?.EncodedFormat == SKEncodedImageFormat.Png;
    }

    private static string Key(string modId, string relativePath) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{modId}\n{relativePath.ToUpperInvariant()}")));

    private async Task SaveAsync(string path, byte[] png, CancellationToken cancellationToken)
    {
        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.GetDirectoryName(path)!);
        var temp = $"{path}.{_fileSystem.Path.GetRandomFileName()}.tmp";
        try
        {
            await _fileSystem.File.WriteAllBytesAsync(temp, png, cancellationToken);
            _fileSystem.File.Move(temp, path, overwrite: true);
        }
        finally
        {
            if (_fileSystem.File.Exists(temp))
            {
                _fileSystem.File.Delete(temp);
            }
        }
    }

    // Says which picture without where it is: pictures and their paths never go into a log (ADR-0049 §5).
    private static Result<byte[]> Refused(string reason) =>
        Result.Failure<byte[]>(new Error(DiagnosticCodes.ModPictureUnreadable, $"A picture couldn't be shown: {reason}."));
}
