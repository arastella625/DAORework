using System.IO.Abstractions.TestingHelpers;
using DAORework.Application.Abstractions;
using DAORework.Application.Profiles;
using DAORework.Application.Saves;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Profiles;
using DAORework.Core.Saves;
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
    public async Task Count_ASaveCopiedInAfterTheBackup_IsNotBackedUp_ThoughItWasWrittenBefore()
    {
        await _store.CreateAsync("A", []); // At the epoch.
        AddSave("Aeducan", "Slot_1", DateTimeOffset.UnixEpoch.AddMinutes(-1), copiedIn: DateTimeOffset.UnixEpoch.AddMinutes(30));

        Assert.Equal(new SavesNotBackedUp(1, 1, true), (await Count()).Value);
    }

    [Fact]
    public async Task Count_ANewestBackupThatCantBeRead_IsNotCountedOn_TheOneBeforeItIs()
    {
        AddSave("Aeducan", "Slot_1", DateTimeOffset.UnixEpoch.AddSeconds(30));
        await _store.CreateAsync("A", []); // At the epoch.
        _store.Backups.Add(new SaveBackup("A-damaged.zip", DateTimeOffset.UnixEpoch.AddHours(1), 1)); // Saves unknown.

        Assert.Equal(new SavesNotBackedUp(1, 1, true), (await Count()).Value);
    }

    [Fact]
    public async Task Count_OnlyABackupThatCantBeRead_IsAsIfThereWereNone()
    {
        AddSave("Aeducan", "Slot_1", DateTimeOffset.UnixEpoch);
        _store.Backups.Add(new SaveBackup("A-damaged.zip", DateTimeOffset.UnixEpoch.AddHours(1), 1));

        Assert.Equal(new SavesNotBackedUp(1, 1, false), (await Count()).Value);
    }

    [Fact]
    public async Task Count_SavesThatCantBeRead_FailWithACode_InsteadOfThrowing()
    {
        var unreadable = new UnreadableDirectoryFileSystem();
        unreadable.AddDirectory(GamePaths.CharactersDirectory(_documents));

        var counted = await new CountSavesNotBackedUp(new GetProfile(_repository), _store, unreadable, new FakeKnownFolders()).ExecuteAsync(new ListSaveBackupsRequest("A"));

        Assert.Equal(DiagnosticCodes.SavesUnreadable, counted.Error!.Code); // A failure has an error.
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

    [Theory]
    [InlineData("%2e%2e")] // Would open the folder above every profile's backups.
    [InlineData("a%41b")] // Would open the backups of a profile named aAb.
    public async Task OpenFolder_ANameALinkCouldReadAsAnotherFolder_OpensOnlyTheOneChecked(string profile)
    {
        _repository.Profiles[profile] = new RuntimeProfile { Name = profile, UserDocumentsDirectory = _documents };
        var folder = _store.FolderOf(profile) + Path.DirectorySeparatorChar;
        _fileSystem.AddDirectory(folder);

        var opened = await new OpenSaveBackupsFolder(new GetProfile(_repository), _store, _fileSystem, _launcher).ExecuteAsync(new ListSaveBackupsRequest(profile));

        // Windows reads %2e and %41 in a link as . and A; where a link keeps them, the folder itself opens.
        if (_launcher.Opened is { } link)
        {
            Assert.Equal(folder, link.LocalPath);
        }
        else
        {
            Assert.Equal(DiagnosticCodes.SaveBackupFolderNotOpened, opened.Error!.Code); // Nothing opened: a failure.
        }
    }

    private Task<Result<SavesNotBackedUp>> Count(string profile = "A") =>
        new CountSavesNotBackedUp(new GetProfile(_repository), _store, _fileSystem, new FakeKnownFolders()).ExecuteAsync(new ListSaveBackupsRequest(profile));

    private Task<Result> Open() =>
        new OpenSaveBackupsFolder(new GetProfile(_repository), _store, _fileSystem, _launcher).ExecuteAsync(new ListSaveBackupsRequest("A"));

    // A save is its .das file and the picture beside it, which isn't counted again. A copy keeps when it was written.
    private void AddSave(string character, string slot, DateTimeOffset written, DateTimeOffset? copiedIn = null)
    {
        var folder = Path.Combine(GamePaths.CharactersDirectory(_documents), character, "Saves", slot);
        foreach (var name in new[] { slot + ".das", "screen.dds" })
        {
            _fileSystem.AddFile(Path.Combine(folder, name), new MockFileData([1]) { LastWriteTime = written, CreationTime = copiedIn ?? written });
        }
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
