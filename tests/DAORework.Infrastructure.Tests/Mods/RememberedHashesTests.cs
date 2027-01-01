using System.IO.Abstractions.TestingHelpers;
using System.Security.Cryptography;
using System.Text;
using DAORework.Core.Diagnostics;
using DAORework.Infrastructure.Mods;
using DAORework.Infrastructure.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DAORework.Infrastructure.Tests.Mods;

/// <summary>
/// ADR-0062. Each test changes a file's bytes and then sets its size and time as they were: a hash that stays the old
/// one shows the file was not read again, which is exactly the limit the ADR accepts for reading and planning.
/// </summary>
public sealed class RememberedHashesTests
{
    private static readonly string _path = MockUnixSupport.Path(@"C:\Docs\packages\core\override\hair.dds");
    private static readonly DateTime _now = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime _anHourAgo = _now.AddHours(-1);

    private readonly MockFileSystem _fileSystem = new();
    private readonly RememberedHashes _hashes;

    public RememberedHashesTests()
    {
        _hashes = HashMemory.Start(_fileSystem, new FakeTimeProvider(new DateTimeOffset(_now)));
    }

    [Fact]
    public async Task AFileWithTheSameSizeAndTime_IsNotReadAgain()
    {
        Write("hair v1", _anHourAgo);
        await HashAsync();

        Write("hair v2", _anHourAgo);

        Assert.Equal(Sha("hair v1"), await HashAsync());
    }

    [Fact]
    public async Task AFileWhoseSizeChanged_IsReadAgain()
    {
        Write("hair v1", _anHourAgo);
        await HashAsync();

        Write("hair v10", _anHourAgo);

        Assert.Equal(Sha("hair v10"), await HashAsync());
    }

    [Fact]
    public async Task AFileWhoseTimeChanged_IsReadAgain()
    {
        Write("hair v1", _anHourAgo);
        await HashAsync();

        Write("hair v2", _anHourAgo.AddMinutes(1));

        Assert.Equal(Sha("hair v2"), await HashAsync());
    }

    [Fact]
    public async Task AFileWrittenTooRecentlyToTrustItsTime_IsReadEveryTime()
    {
        var justNow = _now - RememberedHashes.Settled + TimeSpan.FromMilliseconds(1);
        Write("hair v1", justNow);
        await HashAsync();

        Write("hair v2", justNow);

        Assert.Equal(Sha("hair v2"), await HashAsync());
    }

    [Fact]
    public async Task AFileWithATimeAheadOfTheClock_IsReadEveryTime()
    {
        Write("hair v1", _now.AddDays(1));
        await HashAsync();

        Write("hair v2", _now.AddDays(1));

        Assert.Equal(Sha("hair v2"), await HashAsync());
    }

    [Fact]
    public async Task ReadingAgain_AHashTakenFromMemory_IsReadAgain_AndWhatItFindsTakesItsPlace()
    {
        Write("hair v1", _anHourAgo);
        await HashAsync();
        await HashAsync(); // Taken from memory.
        Write("hair v2", _anHourAgo);

        var folder = _fileSystem.Path.GetDirectoryName(_path)!;
        var readAgain = (await _hashes.ReadAgainAsync(folder, ["hair.dds", "gone.dds"], CancellationToken.None)).Value;

        Assert.Equal(Sha("hair v2"), Assert.Single(readAgain).Value);
        Assert.Equal(Sha("hair v2"), await HashAsync());
    }

    [Fact]
    public async Task ReadingAgain_AHashJustReadAndNeverTakenFromMemory_IsNotReadTwice()
    {
        Write("hair v1", _anHourAgo);
        await HashAsync(); // Read, as a command plans.
        Write("hair v2", _anHourAgo);

        var readAgain = await _hashes.ReadAgainAsync(_fileSystem.Path.GetDirectoryName(_path)!, ["hair.dds"], CancellationToken.None);

        Assert.Equal(Sha("hair v1"), readAgain.Value["hair.dds"]); // The same guarantee as before ADR-0062: read once, at planning.
    }

    [Fact]
    public async Task ReadingAgain_AFileThatCanNotBeRead_Fails()
    {
        _fileSystem.AddFile(_path, new MockFileData("hair") { AllowedFileShare = FileShare.None });

        var result = await _hashes.ReadAgainAsync(_fileSystem.Path.GetDirectoryName(_path)!, ["hair.dds"], CancellationToken.None);

        Assert.Equal(DiagnosticCodes.ModApplyFailed, result.Error!.Code);
    }

    [Fact]
    public async Task AMissingFile_IsLeftOut()
    {
        Assert.Empty(await _hashes.HashAllAsync(_fileSystem.Path.GetDirectoryName(_path)!, ["hair.dds"], CancellationToken.None));
    }

    [Fact]
    public async Task AFileThatCanNotBeRead_Throws_ForTheReaderToReport()
    {
        _fileSystem.AddFile(_path, new MockFileData("hair") { AllowedFileShare = FileShare.None });

        await Assert.ThrowsAnyAsync<IOException>(HashAsync);
    }

    private static string Sha(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    private async Task<string> HashAsync() =>
        (await _hashes.HashAllAsync(_fileSystem.Path.GetDirectoryName(_path)!, ["hair.dds"], CancellationToken.None))["hair.dds"];

    private void Write(string text, DateTime written)
    {
        _fileSystem.AddFile(_path, new MockFileData(text));
        _fileSystem.File.SetLastWriteTimeUtc(_path, written);
    }
}
