using System.IO.Abstractions;
using DAORework.Application.Common;
using DAORework.Core.Diagnostics;
using DAORework.Infrastructure.Mods;
using Microsoft.Extensions.Options;
using SkiaSharp;
using Xunit;

namespace DAORework.Infrastructure.Tests.Mods;

/// <summary>Thumbnails of a mod's pictures (P2.10-04, ADR-0049 §5) against a real temp folder, with pictures the tests draw.</summary>
public sealed class SkiaModThumbnailsTests : IDisposable
{
    private const string ModId = "long-hair-abc123";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "DAORework.Tests", Guid.NewGuid().ToString("N"));

    public SkiaModThumbnailsTests() => Directory.CreateDirectory(_directory);

    private string ModFolder => Path.Combine(_directory, "library", ModId);

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Theory]
    [InlineData("shots/after.png", SKEncodedImageFormat.Png)]
    [InlineData("before.jpg", SKEncodedImageFormat.Jpeg)]
    [InlineData("old.webp", SKEncodedImageFormat.Webp)]
    public async Task Read_ShrinksAPicture_AndKeepsTheSmallCopy(string relativePath, SKEncodedImageFormat format)
    {
        Draw(relativePath, 1200, 600, format);
        var thumbnails = Create();

        var first = await thumbnails.ReadAsync(ModId, relativePath, CancellationToken.None);

        Assert.True(first.IsSuccess, first.Error?.Message);
        using var small = SKBitmap.Decode(first.Value);
        Assert.Equal(SkiaModThumbnails.MaxEdge, small.Width);
        Assert.Equal(SkiaModThumbnails.MaxEdge / 2, small.Height);
        File.Delete(Path.Combine(ModFolder, relativePath)); // The cache answers now, without the original.
        Assert.Equal(first.Value, (await thumbnails.ReadAsync(ModId, relativePath, CancellationToken.None)).Value);
    }

    [Fact]
    public async Task Read_MakesADamagedSmallCopyAgain()
    {
        Draw("after.png", 900, 900, SKEncodedImageFormat.Png);
        var thumbnails = Create();
        var first = await thumbnails.ReadAsync(ModId, "after.png", CancellationToken.None);
        var kept = Assert.Single(Directory.GetFiles(Path.Combine(_directory, "thumbnails", ModId)));
        File.WriteAllBytes(kept, first.Value[..(first.Value.Length / 2)]); // Cut short, as by a crash: its header still says PNG.

        var again = await thumbnails.ReadAsync(ModId, "after.png", CancellationToken.None);

        Assert.Equal(first.Value, again.Value);
        Assert.Equal(first.Value, File.ReadAllBytes(kept));
    }

    [Theory]
    [InlineData("../other-mod/shot.png")]
    [InlineData("hair.dds")]
    [InlineData("notes.txt")]
    public async Task Read_RefusesWhatIsNotAPictureInsideTheModsFolder(string relativePath)
    {
        Draw("../other-mod/shot.png", 10, 10, SKEncodedImageFormat.Png);

        var result = await Create().ReadAsync(ModId, relativePath, CancellationToken.None);

        Assert.Equal(DiagnosticCodes.ModPictureUnreadable, result.Error!.Code);
    }

    [Fact]
    public async Task Read_RefusesAFileThatOnlyHasAPicturesName()
    {
        Directory.CreateDirectory(ModFolder);
        File.WriteAllText(Path.Combine(ModFolder, "fake.png"), "MZ this is a program");

        var result = await Create().ReadAsync(ModId, "fake.png", CancellationToken.None);

        Assert.Equal(DiagnosticCodes.ModPictureUnreadable, result.Error!.Code);
        Assert.DoesNotContain(_directory, result.Error.Message, StringComparison.Ordinal); // No paths in what may be logged.
    }

    private SkiaModThumbnails Create() => new(new FileSystem(), Options.Create(new DaoReworkOptions { AppDataDirectory = _directory }));

    private void Draw(string relativePath, int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.SteelBlue);
        var path = Path.GetFullPath(Path.Combine(ModFolder, relativePath));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var data = bitmap.Encode(format, 95);
        File.WriteAllBytes(path, data.ToArray());
    }
}
