using System.IO.Abstractions.TestingHelpers;
using DAORework.Application.Abstractions;
using DAORework.Core.Saves;
using Xunit;
using static DAORework.Infrastructure.Tests.Saves.PutBackRig;

namespace DAORework.Infrastructure.Tests.Saves;

public sealed class FileSavesPutBackJournalStoreTests : IDisposable
{
    private static readonly SavesPutBackJournal _journal = new("20260801-120000-000-abcd.zip", "20260901-120000-000-abcd-before.zip", IsUndo: true);

    private readonly PutBackRig _rig = new();
    private readonly ISavesPutBackJournalStore _store;

    public FileSavesPutBackJournalStoreTests()
    {
        _store = _rig.Get<ISavesPutBackJournalStore>();
    }

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Start_Load_Delete_RoundTrip_AndLeaveNothing()
    {
        Assert.Null(await _store.LoadAsync(Profile));
        Assert.True(await _store.TryStartAsync(Profile, _journal));
        Assert.Equal(_journal, await _store.LoadAsync(Profile));

        await _store.DeleteAsync(Profile);

        Assert.Null(await _store.LoadAsync(Profile));
        Assert.Empty(_rig.FileSystem.Directory.GetFiles(_rig.BackupsFolder));
    }

    [Fact]
    public async Task Start_WhileThereIsOne_IsRefused_AndKeepsTheFirst()
    {
        await _store.TryStartAsync(Profile, _journal);

        Assert.False(await _store.TryStartAsync(Profile, _journal with { BackupFile = "another.zip" }));

        Assert.Equal(_journal, await _store.LoadAsync(Profile));
    }

    [Fact]
    public async Task Start_OverOneCutShortWhileBeingWritten_Works()
    {
        _rig.FileSystem.AddFile(Path.Combine(_rig.BackupsFolder, "put-back.json.tmp"), new MockFileData("{ \"back"));

        Assert.Null(await _store.LoadAsync(Profile));
        Assert.True(await _store.TryStartAsync(Profile, _journal));

        Assert.Equal(_journal, await _store.LoadAsync(Profile));
    }
}
