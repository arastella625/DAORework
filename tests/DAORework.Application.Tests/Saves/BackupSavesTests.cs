using System.IO.Abstractions.TestingHelpers;
using DAORework.Application.Profiles;
using DAORework.Application.Saves;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Profiles;
using DAORework.Core.Saves;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DAORework.Application.Tests.Saves;

public sealed class BackupSavesTests
{
    private static readonly string _documents = TestPaths.Root("Docs", "BioWare", "Dragon Age");

    private readonly MockFileSystem _fileSystem = new();
    private readonly InMemoryProfileRepository _repository = new();
    private readonly FakeSaveBackupStore _store = new();
    private readonly InMemorySavesPutBackJournals _journals = new();

    public BackupSavesTests()
    {
        _repository.Profiles["A"] = new RuntimeProfile { Name = "A", UserDocumentsDirectory = _documents };
    }

    [Fact]
    public async Task ExecuteAsync_NoSaves_FailsWithoutWriting()
    {
        var result = await Execute("A");

        Assert.Equal(DiagnosticCodes.SaveBackupNothingToBackUp, result.Error!.Code);
        Assert.Empty(_store.Created);
    }

    [Fact]
    public async Task ExecuteAsync_InvalidRetention_FailsBeforeReadingAnything()
    {
        AddSave("Aeducan", "Slot_1", "Slot_1.das");

        Assert.Equal(DiagnosticCodes.SaveBackupRetentionInvalid, (await Execute("A", keep: 0)).Error!.Code);
        Assert.Empty(_store.Created);
    }

    [Fact]
    public async Task ExecuteAsync_UnknownProfile_Fails()
    {
        Assert.Equal(DiagnosticCodes.ProfileNotFound, (await Execute("Nope")).Error!.Code);
    }

    [Fact]
    public async Task ExecuteAsync_Saves_CopiesEveryFileUnderCharactersWithRelativePaths()
    {
        AddSave("Aeducan", "Slot_1", "Slot_1.das", 100);
        AddSave("Aeducan", "Slot_1", "screen.dds", 50);
        AddSave("Cousland", "Slot_2", "Slot_2.das", 10);

        var result = (await Execute("A")).Value;

        Assert.Equal(3, result.FileCount);
        Assert.Equal(160, result.SourceBytes);
        Assert.Equal(
            [Path.Combine("Aeducan", "Saves", "Slot_1", "screen.dds"), Path.Combine("Aeducan", "Saves", "Slot_1", "Slot_1.das"), Path.Combine("Cousland", "Saves", "Slot_2", "Slot_2.das")],
            Assert.Single(_store.Created).Select(f => f.RelativePath));
    }

    [Fact]
    public async Task ExecuteAsync_OverTheLimit_DeletesOnlyTheOldestAfterTheNewBackupExists()
    {
        AddSave("Aeducan", "Slot_1", "Slot_1.das");
        for (var i = 0; i < 3; i++)
        {
            await Execute("A", keep: 2);
        }

        var result = (await Execute("A", keep: 2)).Value;

        Assert.Equal(["A-1.zip"], result.Deleted.Select(b => b.Path));
        Assert.Equal(["A-2.zip", "A-3.zip"], _store.Backups.Select(b => b.Path).Order());
        Assert.Contains(result.Backup, _store.Backups);
    }

    [Fact]
    public async Task ExecuteAsync_LoweringTheLimit_TrimsEverythingOlderInOneRun()
    {
        AddSave("Aeducan", "Slot_1", "Slot_1.das");
        for (var i = 0; i < 4; i++)
        {
            await Execute("A");
        }

        var result = (await Execute("A", keep: 1)).Value;

        Assert.Equal(4, result.Deleted.Count);
        Assert.Equal([result.Backup], _store.Backups);
    }

    [Fact]
    public async Task ExecuteAsync_WhileAPutBackIsUnfinished_IsRefused_AsTheSavesAreAMix()
    {
        AddSave("Aeducan", "Slot_1", "Slot_1.das");
        _journals.Journal = new SavesPutBackJournal("a.zip", "b.zip", IsUndo: false) { SavesFolder = GamePaths.CharactersDirectory(_documents) };

        Assert.Equal(DiagnosticCodes.SavePutBackUnfinished, (await Execute("A")).Error?.Code);
        Assert.Empty(_store.Created);
    }

    private Task<Result<SaveBackupResult>> Execute(string profile, int keep = SaveBackupRetention.DefaultKeepLatest)
    {
        var (getProfile, knownFolders) = (new GetProfile(_repository), new FakeKnownFolders());
        var find = new FindSavesFolder(getProfile, knownFolders, _fileSystem, new FindUnfinishedPutBack(_journals, getProfile, knownFolders, _fileSystem));
        var expire = new ExpireSaveBackups(_store, new FakeOpenBackup(), NullLogger<ExpireSaveBackups>.Instance);
        return new BackupSaves(new HoldSavesFolder(find, new FreeSavesFolder()), _fileSystem, _store, expire).ExecuteAsync(new BackupSavesRequest(profile, keep));
    }

    private void AddSave(string character, string slot, string file, int bytes = 1) =>
        _fileSystem.AddFile(Path.Combine(GamePaths.CharactersDirectory(_documents), character, "Saves", slot, file), new MockFileData(new byte[bytes]));
}
