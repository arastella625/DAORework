using DAORework.Core.Diagnostics;
using DAORework.Core.Headers;
using DAORework.Infrastructure.Headers;
using SkiaSharp;
using Xunit;
using static DAORework.Infrastructure.Tests.Headers.AsepriteBuilder;

namespace DAORework.Infrastructure.Tests.Headers;

/// <summary>Files that can't be a header: too large, damaged, or lying about their lengths (ADR-0065 §2).</summary>
public sealed class HeaderPictureRefusalTests
{
    private static readonly byte[] _red = [255, 0, 0, 255];

    [Fact]
    public void AFileOver4MB_IsTooLarge() => Refused(DiagnosticCodes.HeaderPictureTooLarge, new byte[HeaderPicture.MaxBytes + 1]);

    [Theory]
    [InlineData(2049, 1)]
    [InlineData(1, 65)]
    public void ACanvasOverTheLimit_IsTooLarge_AndOneAtItIsNot(int width, int height)
    {
        Refused(DiagnosticCodes.HeaderPictureTooLarge, new AsepriteBuilder(width, height).Frame(1, Layer("a")).Build());
        using var bitmap = new SKBitmap(width, height);
        using var png = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        Refused(DiagnosticCodes.HeaderPictureTooLarge, png.ToArray());

        Assert.True(HeaderPictureReader.Read(new AsepriteBuilder(2048, 64).Frame(1, Layer("a")).Build()).IsSuccess);
    }

    [Fact]
    public void MoreThan64Frames_IsTooLarge()
    {
        var file = new AsepriteBuilder(1, 1).Frame(1, Layer("a"));
        for (var frame = 1; frame < 65; frame++)
        {
            file.Frame(1);
        }

        Refused(DiagnosticCodes.HeaderPictureTooLarge, file.Build());
    }

    [Fact]
    public void ThousandsOfSmallLayers_AreRefused_BeforeAnyIsDrawn()
    {
        var chunks = Enumerable.Range(0, 5000).Select(_ => Layer("a")).Concat(Enumerable.Range(0, 5000).Select(layer => Cel(layer, 0, 0, 1, 1, _red)));
        var file = new AsepriteBuilder(2048, 64).Frame(1, [.. chunks]).Build();

        var before = GC.GetAllocatedBytesForCurrentThread();
        Refused(DiagnosticCodes.HeaderPictureTooLarge, file);
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 20_000_000); // Drawn, they'd take 2.5 GB.
    }

    [Fact]
    public void ACelThatSaysItsHuge_IsRefused_WithoutUnpackingIt() =>
        Refused(DiagnosticCodes.HeaderPictureTooLarge, new AsepriteBuilder(1, 1).Frame(1, Layer("a"), Cel(0, 0, 0, 65535, 65535, _red)).Build());

    [Fact]
    public void ATilemap_IsNamed_WithWhatToDo()
    {
        var error = Refused(DiagnosticCodes.HeaderPictureLayerUnsupported, new AsepriteBuilder(1, 1).Frame(1, Layer("Castle walls", type: 2)).Build());

        Assert.Contains("Castle walls", error.Message, StringComparison.Ordinal);
        Assert.Contains("Convert To", error.Recommendation, StringComparison.Ordinal);
    }

    [Fact]
    public void NothingToDraw_OrNotAPicture_IsUnreadable()
    {
        Refused(DiagnosticCodes.HeaderPictureUnreadable, new AsepriteBuilder(1, 1).Frame(1, Layer("a", flags: 0)).Build());
        Refused(DiagnosticCodes.HeaderPictureUnreadable, new AsepriteBuilder(0, 1).Frame(1, Layer("a")).Build());
        Refused(DiagnosticCodes.HeaderPictureUnreadable, []);
        Refused(DiagnosticCodes.HeaderPictureUnreadable, "not a picture"u8.ToArray());
        using var bitmap = new SKBitmap(1, 1);
        using var jpeg = bitmap.Encode(SKEncodedImageFormat.Jpeg, 90);
        Refused(DiagnosticCodes.HeaderPictureUnreadable, jpeg.ToArray());
    }

    [Fact]
    public void ACelThatCantBeSo_IsUnreadable()
    {
        byte[][] cels =
        [
            Cel(7, 0, 0, 1, 1, _red), // In no layer.
            Cel(0, 0, 0, 2, 2, _red), // Fewer pixels than it says.
            Cel(0, 0, 0, 2, 2, _red, raw: true),
            Link(0, 0), // To itself.
            Link(0, 9),
        ];
        Assert.All(cels, cel => Refused(DiagnosticCodes.HeaderPictureUnreadable, new AsepriteBuilder(2, 2).Frame(1, Layer("a"), cel).Build()));
        Refused(DiagnosticCodes.HeaderPictureUnreadable, new AsepriteBuilder(2, 2).Frame(1, Layer("a"), Cel(0, 0, 0, 1, 1, _red), Cel(0, 0, 0, 1, 1, _red)).Build());
    }

    [Fact]
    public void AFileCutShortAnywhere_IsAFailure_NeverACrash()
    {
        var file = Sample();
        for (var length = 0; length < file.Length; length++)
        {
            Assert.True(HeaderPictureReader.Read(file.AsMemory(0, length)).IsFailure, $"Cut to {length} of {file.Length}.");
        }

        var gif = GifFixture.TwoFrames();
        for (var length = 0; length < gif.Length; length++)
        {
            // Cut after its first frame, it's still a whole picture.
            var read = HeaderPictureReader.Read(gif.AsMemory(0, length));
            Assert.True(read.IsFailure || length > 40, $"Cut to {length} of {gif.Length}.");
        }
    }

    [Fact]
    public void AFileWithBytesChanged_IsReadOrRefused_NeverACrash()
    {
        var random = new Random(65);
        byte[][] files = [Sample(), GifFixture.TwoFrames()];
        for (var round = 0; round < 20_000; round++)
        {
            var file = (byte[])files[round % 2].Clone();
            for (var changes = random.Next(1, 5); changes > 0; changes--)
            {
                file[random.Next(file.Length)] = (byte)random.Next(256);
            }

            var read = HeaderPictureReader.Read(file);
            Assert.True(read.IsFailure || read.Value.Layers.All(layer => layer.Frames.Count == read.Value.FrameTimes.Count));
        }
    }

    private static byte[] Sample() =>
        new AsepriteBuilder(2, 2, depth: 8)
            .Frame(100, Palette([0, 0, 0, 0], _red), OldPalette(_red), Layer("group", type: 1), Layer("far", level: 1), Layer("a"), Cel(1, 0, 0, 2, 2, [1, 0, 1, 0]), Cel(2, -1, 1, 2, 1, [1, 1], raw: true))
            .Frame(50, Link(1, 0))
            .Build();

    private static Core.Common.Error Refused(string code, byte[] file)
    {
        var error = HeaderPictureReader.Read(file).Error;
        Assert.Equal(code, error?.Code);
        return error!; // Equal above fails on null.
    }
}
