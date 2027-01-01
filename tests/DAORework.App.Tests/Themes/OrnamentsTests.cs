using System.Buffers.Binary;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using DAORework.App.Themes;
using DAORework.App.Views;
using SkiaSharp;
using Xunit;

namespace DAORework.App.Tests.Themes;

/// <summary>
/// ADR-0052 §2 and §3: the App carries only the masks it draws, each grey with alpha, at 1x and 2x, at the size its name
/// says; <c>Assets/Ornaments/manifest.txt</c> lists them, and every mark a view draws is in it. Reads the App's sources,
/// which tests may do: they are not a layer.
/// </summary>
public sealed partial class OrnamentsTests
{
    private static readonly string _folder =
        Path.Combine(ViewsUseTokensTests.RepositoryRoot(), "src", "DAORework.App", "Assets", "Ornaments");

    private static readonly string[] _listed = File.ReadLines(Path.Combine(_folder, "manifest.txt"))
        .Select(line => line.Trim())
        .Where(line => line.Length > 0 && !line.StartsWith('#'))
        .ToArray();

    [Fact]
    public void TheFolder_IsExactlyTheManifest_AtOneAndTwoTimes()
    {
        var expected = _listed.SelectMany(name => new[] { $"{name}.png", Twice(name) }).Order(StringComparer.Ordinal);
        var found = Directory.EnumerateFiles(_folder, "*.png").Select(Path.GetFileName).Order(StringComparer.Ordinal);

        Assert.Equal(expected, found);
    }

    [Fact]
    public void EveryMask_IsGreyWithAlpha_AtTheSizeItsNameSays()
    {
        foreach (var name in _listed)
        {
            var size = int.Parse(SizeInName().Match(name).Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            var once = Header(Path.Combine(_folder, $"{name}.png"));
            var twice = Header(Path.Combine(_folder, Twice(name)));

            Assert.True(once.IsGreyWithAlpha && twice.IsGreyWithAlpha, $"{name} isn't 8-bit grey with alpha.");
            var tall = CutInThree().IsMatch(name) ? 3 * size : size; // Corner, period, corner (ADR-0067 §3 and §6).
            Assert.True(once.Height == tall, $"{name}.png is {once.Height} px tall, not {tall}.");
            Assert.True(twice.Width == once.Width * 2 && twice.Height == once.Height * 2, $"{Twice(name)} isn't twice {name}.png.");
        }
    }

    // On the window's thread, as a scene's colors are Avalonia's: made on another, they take the thread from the next test (#336).
    [AvaloniaFact]
    public void TheManifest_IsExactlyWhatTheViewsDraw_ShadedAndBare()
    {
        var headlines = HeadlineMarks.All.Values.Select(mark => (mark.Mark, HeadlineMarks.Size)).Distinct() // The nail is on two.
            .Append((HeadlineMarks.Doors, HeadlineMarks.DoorsSize)).Concat(HeadlineMarks.SmallDoors.Select(mark => (mark, HeadlineMarks.SmallDoorSize)));
        var crests = ModCrests.All.Values.SelectMany(mark => new[] { (mark, ModCrests.RowSize), (mark, ModCrests.PageSize) });
        var drawn = headlines.Concat(crests).Concat(FirstRunMarks.All).SelectMany(mark => new[] { $"{mark.Item1}@{mark.Item2}", $"{mark.Item1}-bare@{mark.Item2}" });

        var backdrops = AppThemes.All.Select(theme => HeaderScene.For(theme, GreyColors())).OfType<HeaderScene>()
            .SelectMany(scene => scene.Layers).Select(layer => $"{layer.Mask}@{HeaderScene.BandHeight}");

        // The kit's pieces are named in the views (ADR-0067): Mask="frame-card@16", or a setter's Value.
        var kit = Directory.EnumerateFiles(Path.GetFullPath(Path.Combine(_folder, "..", "..")), "*.axaml", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .SelectMany(file => KitPieceInView().Matches(File.ReadAllText(file))).Select(match => match.Groups[1].Value).Concat(NextStepIcons.All.Values.Select(icon => icon.Mask)).Distinct();

        // The pictures (Art Passes 27 and 32) are named with their size, Mark="place-…" Size="120", and have no bare drawing.
        var pictures = Directory.EnumerateFiles(Path.GetFullPath(Path.Combine(_folder, "..", "..", "Views")), "*.axaml")
            .SelectMany(file => PictureInView().Matches(File.ReadAllText(file))).Select(match => $"{match.Groups[1].Value}@{match.Groups[2].Value}").Distinct();
        kit = kit.Concat(pictures);

        Assert.Equal(drawn.Concat(backdrops).Concat(kit).Order(StringComparer.Ordinal), _listed.Where(name => !IsClip(name)).Order(StringComparer.Ordinal));
        Assert.All(_listed.Where(IsClip), clip => Assert.Contains(StillOf(clip), _listed)); // TintedMask looks for a clip by its still's name.
    }

    [Fact]
    public void EveryClip_IsFramesOfItsStill_WithinTheBudget_AndRestsOnIt()
    {
        foreach (var clip in _listed.Where(IsClip))
        {
            foreach (var (file, still) in new[] { ($"{clip}.png", $"{StillOf(clip)}.png"), (Twice(clip), Twice(StillOf(clip))) })
            {
                using var strip = SKBitmap.Decode(Path.Combine(_folder, file));
                using var rest = SKBitmap.Decode(Path.Combine(_folder, still));
                var frames = strip.Width / rest.Width;

                Assert.True(strip.Height == rest.Height && strip.Width == frames * rest.Width, $"{file} isn't whole frames of {still}.");
                Assert.InRange(frames, 2, 48); // ADR-0057 §6, and 400 KB at 2x.
                Assert.True(new FileInfo(Path.Combine(_folder, file)).Length <= 400_000, $"{file} is over 400 KB.");
                var rests = !clip.EndsWith("-idle", StringComparison.Ordinal); // An arrival, or the bar that lifts off.
                if (rests)
                {
                    Assert.True((frames - 1) / 12d <= 1.5, $"{file} takes longer than 1.5 seconds to come to rest.");
                }
                else
                {
                    Assert.True(frames / 12d >= 3, $"{file} goes round in under 3 seconds.");
                }

                var resting = rests ? frames - 1 : 0;
                var apart = Apart(strip, resting * rest.Width, rest);
                Assert.True(apart < 4, $"{file} rests {apart:0.0} levels from {still}, so it would jump.");
            }
        }
    }

    [Fact]
    public void EveryBackdropTile_MeetsItselfSideways_AndALooksThreeAreWithinTheBudget()
    {
        var tiles = _listed.Where(name => name.StartsWith("backdrop-", StringComparison.Ordinal)).ToList();
        foreach (var name in tiles)
        {
            using var tile = SKBitmap.Decode(Path.Combine(_folder, $"{name}.png"));
            Assert.Equal((HeaderScene.TileWidth, HeaderScene.BandHeight), (tile.Width, tile.Height));

            var seam = Between(tile, tile.Width - 1, 0);
            var inside = Enumerable.Range(0, tile.Width - 1).Max(x => Between(tile, x, x + 1));
            Assert.True(seam <= inside, $"{name} has a seam: its edges are {seam:0.0} apart, and no two columns inside more than {inside:0.0}.");
        }

        Assert.All(tiles.GroupBy(name => name.Split('-')[1]), look =>
            Assert.True(look.Sum(name => new FileInfo(Path.Combine(_folder, Twice(name))).Length) <= 600_000, $"{look.Key}'s backdrop is over 600 KB at 2x."));
    }

    private static ResourceDictionary GreyColors()
    {
        var colors = new ResourceDictionary();
        foreach (var token in ThemeTokens.Colors)
        {
            colors[ThemeTokens.ColorKey(token)] = Avalonia.Media.Colors.Gray; // Only the layers' names are wanted here.
        }

        return colors;
    }

    // How far apart two columns are, on average, in what they show.
    private static double Between(SKBitmap tile, int left, int right) =>
        Enumerable.Range(0, tile.Height).Average(y => Math.Abs(tile.GetPixel(left, y).Alpha - tile.GetPixel(right, y).Alpha));

    private static bool IsClip(string name) => ClipInName().IsMatch(name);

    private static string StillOf(string clip) => ClipInName().Replace(clip, string.Empty);

    private static string Twice(string name) => AtSize().Replace(name, "$1@2x") + ".png";

    // How far apart a frame and the still are, on average, where either draws anything. Grey counts as much as it shows.
    private static double Apart(SKBitmap strip, int left, SKBitmap still)
    {
        double sum = 0;
        var drawn = 0;
        for (var x = 0; x < still.Width; x++)
        {
            for (var y = 0; y < still.Height; y++)
            {
                var (a, b) = (strip.GetPixel(left + x, y), still.GetPixel(x, y));
                if (a.Alpha > 0 || b.Alpha > 0)
                {
                    sum += Math.Abs(a.Alpha - b.Alpha) + (Math.Abs(a.Red - b.Red) * Math.Min(a.Alpha, b.Alpha) / 255d);
                    drawn++;
                }
            }
        }

        return sum / drawn;
    }

    // A PNG's IHDR: width and height, bit depth 8 and colour type 4 (grey with alpha).
    private static (int Width, int Height, bool IsGreyWithAlpha) Header(string path)
    {
        var bytes = new byte[26];
        using (var stream = File.OpenRead(path))
        {
            stream.ReadExactly(bytes);
        }

        var width = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4));
        var height = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20, 4));
        return (width, height, bytes[24] == 8 && bytes[25] == 4);
    }

    [GeneratedRegex(@"@(\d+)")]
    private static partial Regex SizeInName();

    [GeneratedRegex(@"(@\d+)")]
    private static partial Regex AtSize();

    [GeneratedRegex(@"-(arrive|idle|undo)$")]
    private static partial Regex ClipInName();

    [GeneratedRegex(@"^(frame|button|scroll)-")]
    private static partial Regex CutInThree();

    [GeneratedRegex(@"(?:Mask|Value|Icon)=""([a-z-]+@\d+)""")]
    private static partial Regex KitPieceInView();

    [GeneratedRegex(@"Mark=""((?:picture|place)-[a-z-]+)""\s+Size=""(\d+)""")]
    private static partial Regex PictureInView();
}
