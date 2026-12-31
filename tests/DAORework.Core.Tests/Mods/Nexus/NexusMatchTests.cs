using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Nexus;
using Xunit;

namespace DAORework.Core.Tests.Mods.Nexus;

/// <summary>What counts as the same file on Nexus, and the sentence that follows (ADR-0074 §3 and §4).</summary>
public sealed class NexusMatchTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly DownloadedFile _download = new("Extra Dog Slot-664-1-41.zip", "abc", 500);

    [Theory]
    [InlineData("VERIFIED", NexusAnswerKind.ScanPassed)]
    [InlineData("INTERNALLY_VERIFIED", NexusAnswerKind.ScanPassed)]
    [InlineData("MANUALLY_VERIFIED", NexusAnswerKind.ScanPassed)]
    [InlineData("QUARANTINED", NexusAnswerKind.Quarantined)]
    [InlineData("TOO_LARGE", NexusAnswerKind.TooLarge)]
    [InlineData("NOT_SCANNED", NexusAnswerKind.NotScanned)]
    [InlineData("PARTIAL", NexusAnswerKind.NotScanned)]
    [InlineData("SOMETHING_NEW", NexusAnswerKind.NotScanned)]
    [InlineData(null, NexusAnswerKind.NotScanned)]
    public void Answer_EachScanStatus_IsWhatThePlayerIsTold(string? status, NexusAnswerKind expected)
    {
        Assert.Equal(expected, NexusMatch.Answer(_download, [File() with { ScanStatus = status }], _now).Kind);
    }

    [Fact]
    public void Answer_AnotherSizeOrGame_IsNoMatch()
    {
        var answer = NexusMatch.Answer(_download, [File() with { SizeBytes = 501 }, File() with { GameDomain = "skyrim" }], _now);

        Assert.Equal(new NexusAnswer(NexusAnswerKind.NoMatch, _now), answer);
        Assert.Equal("Nexus doesn't have this exact file. It may come from another site, or have been changed.", NexusWords.Of(answer));
    }

    [Theory]
    [InlineData("Extra Dog Slot-664-1-41.zip", 664)]
    [InlineData("Extra Dog Slot 1.41 664 1.41 2026-11-10T23-35Z h5CLGYWD.zip", 664)]
    [InlineData("dog.zip", 9999)] // No page in the name: the newest.
    [InlineData("Dog-6640-1.zip", 9999)] // 6640 isn't 664.
    [InlineData("Dog 1.664.zip", 9999)] // Part of a version.
    public void Answer_SeveralPagesHoldIt_IsTheOneTheDownloadNames_ElseTheNewest(string name, int expected)
    {
        var answer = NexusMatch.Answer(_download with { Name = name }, [File(), File() with { ModId = 9999, UploadedAt = 2 }], _now);

        Assert.Equal(expected, answer.ModId);
    }

    [Theory]
    [InlineData("MAIN", "published", false)]
    [InlineData("OLD_VERSION", "published", false)]
    [InlineData("ARCHIVED", "published", true)]
    [InlineData("REMOVED", "published", true)]
    [InlineData("MAIN", "hidden", true)]
    public void Answer_Withdrawn_SaysItIsNoLongerOffered(string category, string page, bool withdrawn)
    {
        var answer = NexusMatch.Answer(_download, [File() with { Category = category, PageStatus = page }], _now);

        Assert.Equal(withdrawn, answer.IsWithdrawn);
        Assert.Equal(withdrawn, NexusWords.Of(answer).EndsWith(" It's no longer offered on Nexus.", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Extra Dog Slot", "1.41", "Extra Dog Slot 1.41")]
    [InlineData("DAOLib 0.12.0", "0.12.0", "DAOLib 0.12.0")]
    [InlineData("Hair", "", "Hair")]
    [InlineData("Hair\r\n\u202Eevil\u200B  mod", "1", "Hair evil mod 1")]
    public void Answer_NamesTheFileInPlainText(string name, string version, string expected)
    {
        var answer = NexusMatch.Answer(_download, [File() with { Name = name, Version = version }], _now);

        Assert.Equal($"This is the same file as {expected} on Nexus. Nexus's virus scan found nothing.", NexusWords.Of(answer));
    }

    [Fact]
    public void Answer_AVeryLongName_IsCut()
    {
        var answer = NexusMatch.Answer(_download, [File() with { Name = new string('a', 5000) }], _now);

        Assert.Equal(101, answer.FileName!.Length);
    }

    [Fact]
    public void Words_NeverPromise()
    {
        var all = Enum.GetValues<NexusAnswerKind>().Select(k => NexusWords.Of(new NexusAnswer(k, _now, "Dog", 664, IsWithdrawn: true)));

        Assert.All(all, words => Assert.DoesNotContain("safe", words, StringComparison.OrdinalIgnoreCase));
        Assert.All(all, words => Assert.DoesNotContain("verified", words, StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(5, "1 minute")]
    [InlineData(61, "2 minutes")]
    [InlineData(11 * 60, "11 minutes")]
    [InlineData(61 * 60, "2 hours")]
    public void SlowDown_RoundsUp(int seconds, string expected)
    {
        Assert.Equal($"Nexus asked us to slow down. Try again in {expected}.", NexusWords.SlowDown(TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public void WaitAt_AMomentPastTheLongestWait_IsNoWait()
    {
        // A clock put back a year would otherwise stop the check for a year.
        Assert.Null(new NexusChecks { AskAgainAtUtc = _now.AddDays(365) }.WaitAt(_now));
        Assert.Null(new NexusChecks { AskAgainAtUtc = _now }.WaitAt(_now));
        Assert.Equal(TimeSpan.FromMinutes(5), new NexusChecks { AskAgainAtUtc = _now.AddMinutes(5) }.WaitAt(_now));
    }

    private static NexusFile File() => new("dragonage", 664, "Extra Dog Slot", "1.41", 500, 1) { ScanStatus = "VERIFIED", Category = "MAIN", PageStatus = "published" };
}
