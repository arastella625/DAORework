using System.IO.Abstractions.TestingHelpers;
using DAORework.Application.Abstractions;
using DAORework.Core.Saves;
using Xunit;
using static DAORework.Infrastructure.Tests.Saves.PutBackRig;

namespace DAORework.Infrastructure.Tests.Saves;

public sealed class FileSavesPutBackJournalStoreTests : IDisposable
{
    private static readonly SavesPutBackJournal _journal = new("20260801-120000-000-abcd.zip", "20260901-120000-000-abcd-before.zip", IsUndo: true) { SavesFolder = Characters };

    private readonly PutBackRig _rig = new();
    private readonly ISavesPutBackJournalStore _store;

    public FileSavesPutBackJournalStoreTests()
    {
        _store = _rig.Get<ISavesPutBackJournalStore>();
    }

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Start_Load_End_RoundTrip_AndLeaveNothing()
    {
        Assert.Null(await LoadAsync());
        Assert.True(await _store.TryStartAsync(Profile, _journal));
        Assert.Equal(_journal, await LoadAsync());

        await _store.EndAsync(Profile, undone: null);

        Assert.Null(await LoadAsync());
        Assert.Empty(_rig.FileSystem.Directory.GetFiles(_rig.BackupsFolder));
        Assert.Empty(await _store.ListUndoneAsync(Profile));
    }

    [Fact]
    public async Task End_OfAnUndo_SaysWhichPutBackWasUndone_AndAnotherCanStart()
    {
        await _store.TryStartAsync(Profile, _journal);

        await _store.EndAsync(Profile, _journal.BackupFile);

        Assert.Equal([_journal.BackupFile], await _store.ListUndoneAsync(Profile));
        Assert.Empty(await _store.ListUndoneAsync("Another"));
        Assert.Null(await LoadAsync());
        Assert.True(await _store.TryStartAsync(Profile, _journal));
    }

    [Fact]
    public async Task Start_WhileThereIsOne_IsRefused_AndKeepsTheFirst()
    {
        await _store.TryStartAsync(Profile, _journal);

        Assert.False(await _store.TryStartAsync(Profile, _journal with { BackupFile = "another.zip" }));

        Assert.Equal(_journal, await LoadAsync());
    }

    [Fact]
    public async Task Start_OverOneCutShortWhileBeingWritten_Works()
    {
        _rig.FileSystem.AddFile(Path.Combine(_rig.BackupsFolder, "put-back.json.tmp"), new MockFileData("{ \"back"));

        Assert.Null(await LoadAsync());
        Assert.True(await _store.TryStartAsync(Profile, _journal));

        Assert.Equal(_journal, await LoadAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData("\0\0\0\0")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{ \"backupFile\": 3 }")]
    [InlineData("{ \"schemaVersion\": 99 }")]
    [InlineData("{ \"backupFile\": \"../a.zip\", \"beforeFile\": \"b.zip\", \"savesFolder\": \"C:/\" }")]
    public async Task List_ANoteThatCantBeMadeOut_IsStillThere_AndSaysNothingMore(string note)
    {
        _rig.FileSystem.AddFile(Path.Combine(_rig.BackupsFolder, "put-back.json"), new MockFileData(note));

        Assert.Equal([new SavesPutBackNote(Profile, null)], await _store.ListAsync());
    }

    [Fact]
    public async Task SetAside_KeepsTheNoteUnderAnotherName_AndItNoLongerCounts()
    {
        await _store.TryStartAsync(Profile, _journal);

        await _store.SetAsideAsync(Profile);

        Assert.Null(await LoadAsync());
        Assert.Contains("20260901-120000-000-abcd-before.zip", _rig.FileSystem.File.ReadAllText(Assert.Single(_rig.FileSystem.Directory.GetFiles(_rig.BackupsFolder))), StringComparison.Ordinal);
        Assert.True(await _store.TryStartAsync(Profile, _journal));
    }

    private async Task<SavesPutBackJournal?> LoadAsync() => (await _store.ListAsync()).SingleOrDefault()?.Journal;
}
