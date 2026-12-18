using System.IO.Abstractions.TestingHelpers;
using DAORework.Application.Abstractions;
using DAORework.Application.Profiles;
using DAORework.Application.Saves;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Profiles;
using Xunit;

namespace DAORework.Application.Tests.Saves;

/// <summary>The top of Saves (M5): the saves not backed up, and <i>Open folder</i>.</summary>
public sealed class SavesNotBackedUpTests
{
    private static readonly string _documents = TestPaths.Root("Docs", "BioWare", "Dragon Age");

    private readonly MockFileSystem _fileSystem = new();
    private readonly InMemoryProfileRepository _repository = new();
    private readonly FakeSaveBackupStore _store = new();
    private readonly RecordingLauncher _launcher = new();

    public SavesNotBackedUpTests()
    {
        _repository.Profiles["A"] = new RuntimeProfile { Name = "A", UserDocumentsDirectory = _documents };
    }

    [Fact]
    public async Task Count_NoSavesFolder_IsNothing_AndSaysThereIsNoBackup()
    {
        Assert.Equal(new SavesNotBackedUp(0, 0, false), (await Count()).Value);
    }

    [Fact]
    public async Task Count_WithNoBackup_EverySaveIsNotBackedUp_CountedByItsDasFileOnly()
    {
        AddSave("Aeducan", "Slot_1", DateTimeOffset.UnixEpoch);
        AddSave("Cousland", "Slot_2", DateTimeOffset.UnixEpoch);

        Assert.Equal(new SavesNotBackedUp(2, 2, false), (await Count()).Value);
    }

    [Fact]
    public async Task Count_OnlyWhatWasSavedAfterTheNewestBackup()
    {
        AddSave("Aeducan", "Slot_1", DateTimeOffset.UnixEpoch.AddMinutes(-1));
        AddSave("Aeducan", "Slot_2", DateTimeOffset.UnixEpoch.AddSeconds(30)); // After the first backup, before the second.
        AddSave("Cousland", "Slot_3", DateTimeOffset.UnixEpoch.AddMinutes(30));
        await _store.CreateAsync("A", []); // At the epoch.
        await _store.CreateAsync("A", []); // A minute after.

        Assert.Equal(new SavesNotBackedUp(3, 1, true), (await Count()).Value);
    }

    [Fact]
    public async Task Count_UnknownProfile_Fails()
    {
        Assert.Equal(DiagnosticCodes.ProfileNotFound, (await Count("Nope")).Error!.Code);
    }

    [Fact]
    public async Task OpenFolder_BeforeAnyBackup_SaysThereIsNoneYet_AndOpensNothing()
    {
        var opened = await Open();

        Assert.Equal(DiagnosticCodes.SaveBackupFolderMissing, opened.Error!.Code);
        Assert.Null(_launcher.Opened);
    }

    [Fact]
    public async Task OpenFolder_OpensTheStoresOwnFolder_AsAFolder()
    {
        var folder = _store.FolderOf("A");
        _fileSystem.AddDirectory(folder);

        Assert.True((await Open()).IsSuccess);
        Assert.True(_launcher.Opened!.IsFile);
        Assert.Equal(folder + Path.DirectorySeparatorChar, _launcher.Opened.LocalPath);
    }

    private Task<Result<SavesNotBackedUp>> Count(string profile = "A") =>
        new CountSavesNotBackedUp(new GetProfile(_repository), _store, _fileSystem, new FakeKnownFolders()).ExecuteAsync(new ListSaveBackupsRequest(profile));

    private Task<Result> Open() =>
        new OpenSaveBackupsFolder(new GetProfile(_repository), _store, _fileSystem, _launcher).ExecuteAsync(new ListSaveBackupsRequest("A"));

    // A save is its .das file and the picture beside it, which isn't counted again.
    private void AddSave(string character, string slot, DateTimeOffset written)
    {
        var folder = Path.Combine(GamePaths.CharactersDirectory(_documents), character, "Saves", slot);
        _fileSystem.AddFile(Path.Combine(folder, slot + ".das"), new MockFileData([1]) { LastWriteTime = written });
        _fileSystem.AddFile(Path.Combine(folder, "screen.dds"), new MockFileData([1]) { LastWriteTime = written });
    }

    private sealed class RecordingLauncher : IUriLauncher
    {
        public Uri? Opened { get; private set; }

        public Result Open(Uri uri)
        {
            Opened = uri;
            return Result.Success();
        }
    }
}
