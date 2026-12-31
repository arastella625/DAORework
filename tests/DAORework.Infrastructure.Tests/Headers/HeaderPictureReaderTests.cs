using DAORework.Core.Headers;
using DAORework.Infrastructure.Headers;
using SkiaSharp;
using Xunit;
using static DAORework.Infrastructure.Tests.Headers.AsepriteBuilder;

namespace DAORework.Infrastructure.Tests.Headers;

/// <summary>Reading a player's own header (ADR-0065 §2 and §3), from files the tests write and the two we have.</summary>
public sealed class HeaderPictureReaderTests
{
    private static readonly byte[] _red = [255, 0, 0, 255];
    private static readonly byte[] _blue = [0, 0, 255, 255];

    [Fact]
    public void Aseprite_ReadsEachLayersPlace_FramesAndTimes()
    {
        var file = new AsepriteBuilder(2, 1)
            .Frame(2500, Layer("Far"), Layer("ground"), Layer("air "), Layer("NEAR"), Layer("dragon"), Cel(0, 0, 0, 2, 1, [.. _red, .. _blue]), Cel(4, 1, 0, 1, 1, _red, raw: true))
            .Frame(0, Link(0, 0))
            .Build();

        var picture = HeaderPictureReader.Read(file).Value;

        Assert.Equal((2, 1), (picture.Width, picture.Height));
        Assert.Equal([TimeSpan.FromMilliseconds(2500), TimeSpan.FromMilliseconds(100)], picture.FrameTimes);
        Assert.Equal([HeaderLayerPlace.Far, HeaderLayerPlace.Ground, HeaderLayerPlace.Air, HeaderLayerPlace.Near, HeaderLayerPlace.Middle], picture.Layers.Select(layer => layer.Place));
        Assert.Equal([.. _red, .. _blue], Pixels(picture, 0, 0));
        Assert.Equal(picture.Layers[0].Frames[0], picture.Layers[0].Frames[1]); // The very same pixels, not a copy.
        Assert.Equal([0, 0, 0, 0, .. _red], Pixels(picture, 4, 0));
        Assert.Null(picture.Layers[4].Frames[1]);
    }

    [Fact]
    public void Aseprite_CutsACelToTheCanvas_AndFadesItByItsAndItsLayersOpacity()
    {
        var file = new AsepriteBuilder(1, 1).Frame(100, Layer("a", opacity: 128), Cel(0, -1, -1, 3, 2, [.. new byte[16], .. _red, .. _blue], opacity: 128)).Build();

        Assert.Equal([255, 0, 0, 64], Pixels(HeaderPictureReader.Read(file).Value, 0, 0));
    }

    [Fact]
    public void Aseprite_WhoseLayersHaveNoOpacity_DrawsThemWhole()
    {
        var file = new AsepriteBuilder(1, 1, flags: 0).Frame(100, Layer("a", opacity: 0), Cel(0, 0, 0, 1, 1, _red)).Build();

        Assert.Equal(_red, Pixels(HeaderPictureReader.Read(file).Value, 0, 0));
    }

    [Fact]
    public void Aseprite_PassesOverHiddenAndReferenceLayers_AndWhatIsInAHiddenGroup()
    {
        var file = new AsepriteBuilder(1, 1)
            .Frame(100, Layer("off", flags: 0), Layer("reference", flags: 65), Layer("group", flags: 0, type: 1), Layer("inside", level: 1), Layer("tiles", flags: 0, type: 2), Layer("air"), Cel(3, 0, 0, 1, 1, _blue), Cel(5, 0, 0, 1, 1, _red))
            .Build();

        var picture = HeaderPictureReader.Read(file).Value;

        Assert.Equal(HeaderLayerPlace.Air, Assert.Single(picture.Layers).Place);
        Assert.Equal(_red, Pixels(picture, 0, 0));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Aseprite_WithAPalette_DrawsItsColours_AndLeavesTheClearOneOut(bool old)
    {
        var colours = old ? OldPalette([9, 9, 9], _red) : Palette([9, 9, 9, 255], _red);
        var file = new AsepriteBuilder(3, 1, depth: 8).Frame(100, colours, Layer("a"), Cel(0, 0, 0, 3, 1, [0, 1, 200])).Build();
        var onBackground = new AsepriteBuilder(1, 1, depth: 8).Frame(100, colours, Layer("Background", flags: 9), Cel(0, 0, 0, 1, 1, [0])).Build();

        Assert.Equal([0, 0, 0, 0, .. _red, 0, 0, 0, 0], Pixels(HeaderPictureReader.Read(file).Value, 0, 0));
        Assert.Equal([9, 9, 9, 255], Pixels(HeaderPictureReader.Read(onBackground).Value, 0, 0));
    }

    [Fact]
    public void Aseprite_InGreys_DrawsThem()
    {
        var file = new AsepriteBuilder(1, 1, depth: 16).Frame(100, Layer("a"), Cel(0, 0, 0, 1, 1, [77, 200])).Build();

        Assert.Equal([77, 77, 77, 200], Pixels(HeaderPictureReader.Read(file).Value, 0, 0));
    }

    [Fact]
    public void Png_IsOneStillLayerThatDriftsAsNear()
    {
        using var bitmap = new SKBitmap(new SKImageInfo(3, 2, SKColorType.Rgba8888, SKAlphaType.Unpremul));
        bitmap.Erase(new SKColor(10, 20, 30, 128));
        using var png = bitmap.Encode(SKEncodedImageFormat.Png, 100);

        var picture = HeaderPictureReader.Read(png.ToArray()).Value;

        Assert.Equal((3, 2), (picture.Width, picture.Height));
        Assert.Single(picture.FrameTimes);
        Assert.Equal(HeaderLayerPlace.Near, Assert.Single(picture.Layers).Place);
        Assert.Equal([10, 20, 30, 128], Pixels(picture, 0, 0)[..4]);
    }

    [Fact]
    public void Gif_KeepsItsTimes_AndDrawsAFrameOverTheOneBefore()
    {
        var picture = HeaderPictureReader.Read(GifFixture.TwoFrames()).Value;

        Assert.Equal([TimeSpan.FromMilliseconds(500), TimeSpan.FromMilliseconds(100)], picture.FrameTimes);
        Assert.Equal([255, 0, 0, 255, 255, 0, 0, 255], Pixels(picture, 0, 0));
        Assert.Equal([255, 0, 0, 255, 0, 0, 255, 255], Pixels(picture, 0, 1)); // Its second pixel alone is in the file.
    }

    [Fact]
    public void TheStarter_SleepsAndWakesAsTheOwnerSetIt()
    {
        var picture = HeaderPictureReader.Read(File.ReadAllBytes(RepositoryFile("art", "header", "sleeping-ridge.aseprite"))).Value;

        Assert.Equal((1024, 64, 48), (picture.Width, picture.Height, picture.FrameTimes.Count));
        Assert.Equal([HeaderLayerPlace.Far, HeaderLayerPlace.Air, HeaderLayerPlace.Middle, HeaderLayerPlace.Ground], picture.Layers.Select(layer => layer.Place));
        var times = picture.FrameTimes.Select(time => (int)time.TotalMilliseconds).ToList();
        Assert.Equal([2500, 260, 220, 1700, 70, 110, 70, 1300, 240, 320, 2500], times[1..12]);
        Assert.Equal([30, 50, 40, 60], Enumerable.Range(0, 4).Select(nap => (times[nap * 12] + 5000) / 1000));
        Assert.All(picture.Layers, layer => Assert.DoesNotContain(null, layer.Frames));
        Assert.Equal(4, picture.Layers[2].Frames.Distinct().Count()); // Four drawings of the eyes, shared by 48 frames.
    }

    [Fact]
    public void TheMocksBoat_IsRead() =>
        Assert.Equal(4, HeaderPictureReader.Read(File.ReadAllBytes(RepositoryFile("art", "mock", "starter", "header-starter.aseprite"))).Value.Layers.Count);

    private static byte[] Pixels(HeaderPicture picture, int layer, int frame) => picture.Layers[layer].Frames[frame]!.Value.ToArray();

    private static string RepositoryFile(params string[] path)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "DAORework.sln")))
        {
            folder = folder.Parent ?? throw new InvalidOperationException("The tests aren't running inside the repository.");
        }

        return Path.Combine([folder.FullName, .. path]);
    }
}
