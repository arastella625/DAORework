using System.IO.Abstractions.TestingHelpers;
using System.Text.Json.Nodes;
using DAORework.Infrastructure.Mods;
using DAORework.Infrastructure.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;
using Xunit;
using static DAORework.Infrastructure.Tests.Mods.ModScenario;

namespace DAORework.Infrastructure.Tests.Mods;

/// <summary>
/// ADR-0062 §5: hashes are kept between starts. As in <see cref="RememberedHashesTests"/>, a file's bytes are changed and
/// its time set as it was, so a hash that stays the old one shows the file was not read again.
/// </summary>
public sealed class SavedHashesTests
{
    private const string Hair = "hair.dds";

    private static readonly string _folder = MockUnixSupport.Path(@"C:\Docs\override");
    private static readonly string _elsewhere = MockUnixSupport.Path(@"D:\Game\bin_ship");
    private static readonly DateTime _now = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime _anHourAgo = _now.AddHours(-1).AddTicks(1234567); // As NTFS keeps it, to the tick.

    private readonly MockFileSystem _fileSystem = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(_now));
    private readonly KeptLogger<SavedHashes> _log = new();

    [Fact]
    public async Task TheNextStart_DoesNotReadAFileThatStayedTheSame()
    {
        Write(Hair, "hair v1", _anHourAgo);
        await HashAsync(Start(), Hair);

        Write(Hair, "hair v2", _anHourAgo);

        Assert.Equal(Sha("hair v1"), await HashAsync(Start(), Hair));
    }

    [Theory]
    [InlineData("hair v10", 0)]
    [InlineData("hair v2", 1)]
    public async Task TheNextStart_ReadsAFileWhoseSizeOrTimeChangedWhileClosed(string text, int minutesLater)
    {
        Write(Hair, "hair v1", _anHourAgo);
        await HashAsync(Start(), Hair);

        Write(Hair, text, _anHourAgo.AddMinutes(minutesLater));

        Assert.Equal(Sha(text), await HashAsync(Start(), Hair));
    }

    [Fact]
    public async Task BeforeAChange_ASavedHashIsNeverTrusted_AndWhatIsFoundIsSaved()
    {
        Write(Hair, "hair v1", _anHourAgo);
        await HashAsync(Start(), Hair);
        Write(Hair, "hair v2", _anHourAgo);

        var readAgain = await Start().ReadAgainAsync(_folder, [Hair]);

        Assert.Equal(Sha("hair v2"), readAgain.Value[Hair]);
        Assert.Equal(Sha("hair v2"), await HashAsync(Start(), Hair));
    }

    [Fact]
    public async Task AFileWrittenTooRecentlyToTrustItsTime_IsNotSaved()
    {
        Write(Hair, "hair v1", _now);
        await HashAsync(Start(), Hair);
        Write(Hair, "hair v2", _now);
        _clock.Advance(TimeSpan.FromHours(1));

        Assert.Equal(Sha("hair v2"), await HashAsync(Start(), Hair));
    }

    [Fact]
    public async Task ALongReadCutShort_KeepsWhatItReadSoFar()
    {
        Write(Hair, "hair v1", _anHourAgo);
        _fileSystem.AddFile(Full("locked.dds"), new MockFileData("x") { AllowedFileShare = FileShare.None });
        _clock.AutoAdvanceAmount = RememberedHashes.SaveEvery;
        await Assert.ThrowsAnyAsync<IOException>(() => Start().HashAllAsync(_folder, [Hair, "locked.dds"], CancellationToken.None));

        Write(Hair, "hair v2", _anHourAgo);

        Assert.Equal(Sha("hair v1"), await HashAsync(Start(), Hair));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("[]")]
    [InlineData("""{ "schemaVersion": 99, "files": [] }""")]
    [InlineData("""{ "schemaVersion": 1, "files": 3 }""")]
    [InlineData("""{ "schemaVersion": "1", "files": [] }""")]
    [InlineData("""{ "schemaVersion": 1.5, "files": [] }""")]
    [InlineData("""{ "schemaVersion": 1, "schemaVersion": 1, "files": [] }""")]
    public async Task ASavedFileThatCanNotBeRead_IsLogged_AndEveryFileIsRead(string content)
    {
        _fileSystem.AddFile(HashMemory.File, new MockFileData(content));
        Write(Hair, "hair v1", _anHourAgo);

        Assert.Equal(Sha("hair v1"), await HashAsync(Start(), Hair));

        Assert.Single(_log.Entries);
        Assert.Equal([Full(Hair)], SavedPaths()); // And it's a whole file again.
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"abc\"")]
    public async Task ASavedEntryWithoutAWholeHash_IsLeftOut(string sha256)
    {
        Write(Hair, "hair v1", _anHourAgo);
        await HashAsync(Start(), Hair);
        var saved = _fileSystem.File.ReadAllText(HashMemory.File);
        _fileSystem.File.WriteAllText(HashMemory.File, saved.Replace($"\"{Sha("hair v1")}\"", sha256, StringComparison.Ordinal));

        Assert.Equal(Sha("hair v1"), await HashAsync(Start(), Hair));
    }

    [Fact]
    public async Task WhenItCanNotBeSaved_TheHashesAreStillGiven_AndItIsLogged()
    {
        _fileSystem.AddFile(Path.GetDirectoryName(HashMemory.File)!, new MockFileData("x")); // A file where the data folder should be.
        Write(Hair, "hair v1", _anHourAgo);

        Assert.Equal(Sha("hair v1"), await HashAsync(Start(), Hair));

        Assert.Single(_log.Entries);
    }

    [Fact]
    public async Task AFileGoneFromTheFolderJustRead_IsForgotten_AndOneGoneElsewhereIsKept()
    {
        Write(Hair, "hair v1", _anHourAgo);
        var dll = _fileSystem.Path.Combine(_elsewhere, "d3d9.dll");
        _fileSystem.AddFile(dll, new MockFileData("dxvk") { LastWriteTime = _anHourAgo });
        var hashes = Start();
        await HashAsync(hashes, Hair);
        await hashes.HashAllAsync(_elsewhere, ["d3d9.dll"], CancellationToken.None);
        _fileSystem.File.Delete(Full(Hair));
        _fileSystem.File.Delete(dll); // As when its drive isn't plugged in.
        Write("eyes.dds", "eyes", _anHourAgo);

        await HashAsync(Start(), "eyes.dds");

        Assert.Equal([dll, Full("eyes.dds")], SavedPaths().OrderDescending(StringComparer.Ordinal));
    }

    /// <summary>A read cut short leaves something to save, so the next one, with the drive gone, forgot the whole folder.</summary>
    [Fact]
    public async Task AFolderThatIsNotThere_AsWhenItsDriveIsUnplugged_KeepsItsHashes()
    {
        Write(Hair, "hair v1", _anHourAgo);
        _fileSystem.AddFile(Full("locked.dds"), new MockFileData("x") { AllowedFileShare = FileShare.Delete }); // Not readable, but the folder can still go.
        var hashes = Start();
        await Assert.ThrowsAnyAsync<IOException>(() => hashes.HashAllAsync(_folder, [Hair, "locked.dds"], CancellationToken.None));
        _fileSystem.Directory.Delete(_folder, recursive: true);

        Assert.Empty(await hashes.HashAllAsync(_folder, [Hair], CancellationToken.None));

        Assert.Equal([Full(Hair)], SavedPaths());
    }

    [Fact]
    public async Task AReadThatFindsNothingNew_DoesNotWriteTheFileAgain()
    {
        Write(Hair, "hair v1", _anHourAgo);
        await HashAsync(Start(), Hair);
        _fileSystem.File.SetLastWriteTimeUtc(HashMemory.File, _anHourAgo);

        await HashAsync(Start(), Hair);

        Assert.Equal(_anHourAgo, _fileSystem.File.GetLastWriteTimeUtc(HashMemory.File));
    }

    private static string Full(string name) => Path.Combine(_folder, name);

    private static async Task<string> HashAsync(RememberedHashes hashes, string name) =>
        (await hashes.HashAllAsync(_folder, [name], CancellationToken.None))[name];

    private RememberedHashes Start() => HashMemory.Start(_fileSystem, _clock, _log);

    private List<string> SavedPaths() =>
        [.. JsonNode.Parse(_fileSystem.File.ReadAllText(HashMemory.File))!["files"]!.AsArray().Select(f => (string)f!["path"]!)];

    private void Write(string name, string text, DateTime written)
    {
        _fileSystem.AddFile(Full(name), new MockFileData(text));
        _fileSystem.File.SetLastWriteTimeUtc(Full(name), written);
    }
}
