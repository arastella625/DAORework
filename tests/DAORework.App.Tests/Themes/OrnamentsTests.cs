using System.Buffers.Binary;
using System.Text.RegularExpressions;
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
            Assert.True(once.Height == size, $"{name}.png is {once.Height} px tall, not {size}.");
            Assert.True(twice.Width == once.Width * 2 && twice.Height == once.Height * 2, $"{Twice(name)} isn't twice {name}.png.");
        }
    }

    [Fact]
    public void TheManifest_IsExactlyWhatTheViewsDraw_ShadedAndBare()
    {
        var headlines = HeadlineMarks.All.Values.Select(mark => (mark.Mark, HeadlineMarks.Size));
        var crests = ModCrests.All.Values.SelectMany(mark => new[] { (mark, ModCrests.RowSize), (mark, ModCrests.PageSize) });
        var drawn = headlines.Concat(crests).SelectMany(mark => new[] { $"{mark.Item1}@{mark.Item2}", $"{mark.Item1}-bare@{mark.Item2}" });

        Assert.Equal(drawn.Order(StringComparer.Ordinal), _listed.Where(name => !IsClip(name)).Order(StringComparer.Ordinal));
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
                if (clip.EndsWith("-arrive", StringComparison.Ordinal))
                {
                    Assert.True((frames - 1) / 12d <= 1.5, $"{file} takes longer than 1.5 seconds to come to rest.");
                }
                else
                {
                    Assert.True(frames / 12d >= 3, $"{file} goes round in under 3 seconds.");
                }

                var resting = clip.EndsWith("-arrive", StringComparison.Ordinal) ? frames - 1 : 0;
                var apart = Apart(strip, resting * rest.Width, rest);
                Assert.True(apart < 4, $"{file} rests {apart:0.0} levels from {still}, so it would jump.");
            }
        }
    }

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

    [GeneratedRegex(@"-(arrive|idle)$")]
    private static partial Regex ClipInName();
}
