using System.Buffers.Binary;
using System.Text.RegularExpressions;
using DAORework.App.Views;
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
        var expected = _listed.SelectMany(name => new[] { $"{name}.png", $"{name}@2x.png" }).Order(StringComparer.Ordinal);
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
            var twice = Header(Path.Combine(_folder, $"{name}@2x.png"));

            Assert.True(once.IsGreyWithAlpha && twice.IsGreyWithAlpha, $"{name} isn't 8-bit grey with alpha.");
            Assert.True(once.Height == size, $"{name}.png is {once.Height} px tall, not {size}.");
            Assert.True(twice.Width == once.Width * 2 && twice.Height == once.Height * 2, $"{name}@2x.png isn't twice {name}.png.");
        }
    }

    [Fact]
    public void EveryHeadlineMark_IsCarried_ShadedAndBare()
    {
        foreach (var (mark, _) in HeadlineMarks.All.Values)
        {
            Assert.Contains($"{mark}@{HeadlineMarks.Size}", _listed);
            Assert.Contains($"{mark}-bare@{HeadlineMarks.Size}", _listed);
        }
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

    [GeneratedRegex(@"@(\d+)$")]
    private static partial Regex SizeInName();
}
