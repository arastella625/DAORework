using System.IO.Abstractions.TestingHelpers;
using System.Security.Cryptography;
using System.Text;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Saves;
using DAORework.Infrastructure.Saves;
using Xunit;

namespace DAORework.Infrastructure.Tests.Saves;

/// <summary>The one class that writes a player's saves: a file is whole or untouched, and never outside the folder (ADR-0068 §1, §3).</summary>
public sealed class SavesFolderWriterTests
{
    private const string Slot = "Lyra/Saves/Slot_1/Slot_1.das";
    private const string New = "the backup's";
    private const string Old = "the player's";

    private static readonly string _characters = MockUnixSupport.Path(@"D:\Dragon Age\Characters");
    private static readonly string _elsewhere = MockUnixSupport.Path(@"D:\Elsewhere");
    private static readonly DateTimeOffset _written = new(2026, 5, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly MockFileSystem _fileSystem = new();
    private readonly SavesFolderWriter _writer;

    public SavesFolderWriterTests()
    {
        _writer = new SavesFolderWriter(_fileSystem);
    }

    [Fact]
    public async Task Write_ANewSave_MakesItsFolder_AndGivesItItsOwnTime()
    {
        Assert.True((await WriteAsync()).IsSuccess);

        Assert.Equal(New, Read(Slot));
        Assert.Equal(_written.UtcDateTime, _fileSystem.File.GetLastWriteTimeUtc(PathOf(Slot)));
        Assert.Equal(_written.UtcDateTime, _fileSystem.File.GetCreationTimeUtc(PathOf(Slot)));
        AssertNoLeftover();
    }

    [Fact]
    public async Task Write_OverTheSaveThePlanFound_ReplacesIt_AndAgain_ChangesNothing()
    {
        Add(Slot, Old);

        Assert.True((await WriteAsync(replaces: Old)).IsSuccess);
        Assert.True((await WriteAsync(replaces: Old, open: () => throw new InvalidOperationException("Already there, so not read."))).IsSuccess);

        Assert.Equal(New, Read(Slot));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("something else")]
    public async Task Write_OverASaveThePlanDidntFind_LeavesIt(string? replaces)
    {
        Add(Slot, Old);

        Assert.Equal(DiagnosticCodes.SavePutBackChanged, (await WriteAsync(replaces)).Error?.Code);

        Assert.Equal(Old, Read(Slot));
    }

    [Theory]
    [InlineData("the backup'x")] // As long, but not the same.
    [InlineData("half")]
    [InlineData("the backup's and much more than it said")]
    public async Task Write_WhatArrivesIsntWhatWasChecked_LeavesTheOldSave(string arrives)
    {
        Add(Slot, Old);

        Assert.Equal(DiagnosticCodes.SavePutBackFailed, (await WriteAsync(Old, () => new MemoryStream(Encoding.UTF8.GetBytes(arrives)))).Error?.Code);

        Assert.Equal(Old, Read(Slot));
        AssertNoLeftover();
    }

    [Fact]
    public async Task Write_AFileThatUnpacksToFarMoreThanItSaid_IsReadNoFurther()
    {
        using var endless = new Counting(new byte[10_000_000]);

        Assert.Equal(DiagnosticCodes.SavePutBackFailed, (await WriteAsync(open: () => endless)).Error?.Code);

        Assert.InRange(endless.Given, 1, 200_000);
        Assert.Empty(_fileSystem.AllFiles);
    }

    [Fact]
    public async Task Write_TheDiskFails_IsAFailure_AndTheOldSaveStays()
    {
        Add(Slot, Old);

        var failed = await WriteAsync(Old, () => throw new IOException("The disk is full."));

        Assert.Equal((DiagnosticCodes.SavePutBackFailed, "Lyra's Slot 1 couldn't be written.", $"{Slot}: The disk is full."), (failed.Error?.Code, failed.Error?.Message, failed.Error?.Cause));
        Assert.Equal(Old, Read(Slot));
        AssertNoLeftover();
    }

    [Theory]
    [InlineData("Lyra")]
    [InlineData("Lyra/Saves")]
    [InlineData("Lyra/Saves/Slot_1")]
    public async Task AFolderThatIsALink_IsNeverWrittenThrough(string linked)
    {
        _fileSystem.AddDirectory(_elsewhere);
        _fileSystem.AddDirectory(Path.GetDirectoryName(PathOf(linked))!); // Below Characters, so it has one.
        _fileSystem.Directory.CreateSymbolicLink(PathOf(linked), _elsewhere);

        Assert.Equal(DiagnosticCodes.SavePutBackFailed, (await WriteAsync()).Error?.Code);
        Assert.Equal(DiagnosticCodes.SavePutBackFailed, (await _writer.RemoveAsync(_characters, new PutBackRemoval(Slot, Sha(New)))).Error?.Code);
        Assert.True(_writer.RemoveLeftovers(_characters, [Slot]).IsSuccess);

        Assert.Empty(_fileSystem.AllFiles);
        Assert.NotNull(_fileSystem.DirectoryInfo.New(PathOf(linked)).LinkTarget);
    }

    [Fact]
    public async Task CharactersItself_MayBeALink_AsTheDocumentsFolderOftenIs()
    {
        _fileSystem.AddDirectory(_elsewhere);
        _fileSystem.AddDirectory(Path.GetDirectoryName(_characters)!); // It has one.
        _fileSystem.Directory.CreateSymbolicLink(_characters, _elsewhere);

        Assert.True((await WriteAsync()).IsSuccess);
    }

    [Fact]
    public async Task APathOutOfTheFolder_IsNeverWritten()
    {
        var file = new PutBackFile(new SaveBackupEntry("../evil.das", New.Length, _written), Sha(New), null);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _writer.WriteAsync(_characters, file, Backup)); // The rules never let one this far.

        Assert.Empty(_fileSystem.AllFiles);
    }

    [Fact]
    public async Task Remove_ItsOwnCopy_TakesItAndTheFoldersItLeavesEmpty()
    {
        Add(Slot, New);
        Add("Lyra/portrait.dds", "x");

        Assert.True((await _writer.RemoveAsync(_characters, new PutBackRemoval(Slot, Sha(New)))).IsSuccess);
        Assert.True((await _writer.RemoveAsync(_characters, new PutBackRemoval(Slot, Sha(New)))).IsSuccess); // Again, as after a stop.

        Assert.False(_fileSystem.Directory.Exists(PathOf("Lyra/Saves")));
        Assert.True(_fileSystem.File.Exists(PathOf("Lyra/portrait.dds")));
    }

    [Fact]
    public async Task Remove_ASavePlayedSince_LeavesIt()
    {
        Add(Slot, Old);

        Assert.Equal(DiagnosticCodes.SavePutBackChanged, (await _writer.RemoveAsync(_characters, new PutBackRemoval(Slot, Sha(New)))).Error?.Code);

        Assert.Equal(Old, Read(Slot));
    }

    [Fact]
    public void RemoveLeftovers_ClearsOnlyWhatAPutBackLeftHalfWritten()
    {
        Add(Slot + SaveBackupEntryRules.UnfinishedSuffix, "half");
        Add("Lyra/Saves/Slot_2/Slot_2.das", Old);
        Add("Lyra/Saves/Slot_2/notes.tmp", "the player's");

        Assert.True(_writer.RemoveLeftovers(_characters, [Slot, "Lyra/Saves/Slot_2/Slot_2.das"]).IsSuccess);

        Assert.Equal([PathOf("Lyra/Saves/Slot_2/Slot_2.das"), PathOf("Lyra/Saves/Slot_2/notes.tmp")], _fileSystem.AllFiles);
        Assert.False(_fileSystem.Directory.Exists(PathOf("Lyra/Saves/Slot_1")));
    }

    private static string PathOf(string relative) => Path.Combine(_characters, relative.Replace('/', Path.DirectorySeparatorChar));

    private static string Sha(string content) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

    private static MemoryStream Backup() => new(Encoding.UTF8.GetBytes(New));

    private Task<Result> WriteAsync(string? replaces = null, Func<Stream>? open = null) =>
        _writer.WriteAsync(_characters, new PutBackFile(new SaveBackupEntry(Slot, New.Length, _written), Sha(New), replaces is null ? null : Sha(replaces)), open ?? Backup);

    private void Add(string relative, string content) => _fileSystem.AddFile(PathOf(relative), new MockFileData(content));

    private string Read(string relative) => _fileSystem.File.ReadAllText(PathOf(relative));

    private void AssertNoLeftover() => Assert.DoesNotContain(_fileSystem.AllFiles, path => path.EndsWith(".tmp", StringComparison.Ordinal));

    private sealed class Counting(byte[] bytes) : MemoryStream(bytes)
    {
        public int Given { get; private set; }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var read = await base.ReadAsync(buffer, cancellationToken);
            Given += read;
            return read;
        }
    }
}
