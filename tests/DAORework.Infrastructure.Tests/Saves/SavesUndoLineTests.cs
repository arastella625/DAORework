using DAORework.Application.Abstractions;
using DAORework.Core.Mods.Apply;
using DAORework.Core.Saves;
using DAORework.Infrastructure.Saves;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;
using static DAORework.Infrastructure.Tests.Saves.PutBackRig;

namespace DAORework.Infrastructure.Tests.Saves;

/// <summary>An <i>Undo</i> in History with nothing left to do still ends its line, and one older than another says so (ADR-0068 §4).</summary>
public sealed class SavesUndoLineTests : IDisposable
{
    private readonly PutBackRig _rig = new(services =>
    {
        services.AddSingleton<FileSavesPutBackJournalStore>();
        services.Replace(ServiceDescriptor.Singleton<ISavesPutBackJournalStore, StoppableJournals>());
    });

    private StoppableJournals Journals => (StoppableJournals)_rig.Get<ISavesPutBackJournalStore>();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Undo_AfterItsBackupWasPutBackByHand_TakesItsLineAway_AndMakesNoBackup()
    {
        var before = await PutBackOneSaveAsync();
        Assert.True((await _rig.PutBackAsync(before)).IsSuccess); // Put these saves back, on the backup taken first.
        Assert.Equal("quick 2", _rig.Saves[Quick]);
        Assert.Equal(2, (await _rig.HistoryAsync()).Changes.Count);
        var backups = Backups();

        var plan = (await _rig.PlanAsync(before, isUndo: true)).Value;
        Assert.True(plan is { IsEmpty: true, HasSomethingToDo: true });
        Assert.True((await _rig.RunAsync(plan)).IsSuccess);

        var history = await _rig.HistoryAsync();
        Assert.NotEqual(before, Assert.Single(history.Changes).BeforeFile);
        Assert.False(history.IsUnfinished);
        Assert.Equal("quick 2", _rig.Saves[Quick]);
        Assert.Equal(backups, Backups());
    }

    [Fact]
    public async Task Undo_OfOneThatStoppedBeforeItsNote_TakesItsLineAway()
    {
        _rig.Play((Quick, "quick 1"));
        var backup = await _rig.BackUpAsync();
        _rig.Play((Quick, "quick 2"));
        var plan = (await _rig.PlanAsync(backup)).Value;
        Journals.StopsAtStart = true;
        await Assert.ThrowsAsync<StoppedException>(() => _rig.RunAsync(plan));
        Journals.StopsAtStart = false;
        var line = Assert.Single((await _rig.HistoryAsync()).Changes);

        Assert.True((await _rig.PutBackAsync(line.BeforeFile, isUndo: true)).IsSuccess);

        Assert.Empty((await _rig.HistoryAsync()).Changes);
        Assert.Equal("quick 2", _rig.Saves[Quick]);
    }

    [Theory]
    [InlineData(RecoveryChoice.Finish)]
    [InlineData(RecoveryChoice.RollBack)]
    public async Task Undo_WithNothingToDo_StoppedBeforeItsEnd_IsSettledEitherWay(RecoveryChoice choice)
    {
        var before = await PutBackOneSaveAsync();
        _rig.Play((Quick, "quick 2")); // As it was, by the player.
        var plan = (await _rig.PlanAsync(before, isUndo: true)).Value;
        Journals.StopsAtEnd = true;
        await Assert.ThrowsAsync<StoppedException>(() => _rig.RunAsync(plan));
        Journals.StopsAtEnd = false;
        Assert.True((await _rig.HistoryAsync()).IsUnfinished);

        Assert.True((await _rig.RecoverAsync(choice)).IsSuccess);

        var history = await _rig.HistoryAsync();
        Assert.Empty(history.Changes);
        Assert.False(history.IsUnfinished);
        Assert.Equal("quick 2", _rig.Saves[Quick]);
    }

    [Fact]
    public async Task Undo_OfAnOlderOne_SaysSavesWerePutBackSince_AndTheNewestDoesnt()
    {
        var older = await PutBackOneSaveAsync();
        _rig.Play((Quick, "quick 3"));
        await _rig.PutBackAsync(await _rig.BackUpAsync()); // The same already, so not one.
        Assert.False((await _rig.PlanAsync(older, isUndo: true)).Value.PutBackSince);
        var backup = await _rig.BackUpAsync();
        _rig.Play((Quick, "quick 4"));

        await _rig.PutBackAsync(backup);

        var newest = (await _rig.HistoryAsync()).Changes.Single(c => c.BeforeFile != older).BeforeFile;
        Assert.True((await _rig.PlanAsync(older, isUndo: true)).Value.PutBackSince);
        Assert.False((await _rig.PlanAsync(newest, isUndo: true)).Value.PutBackSince);
        Assert.False((await _rig.PlanAsync(older)).Value.PutBackSince); // Putting a backup back isn't an undo.

        _rig.Play((Quick, "quick 4"));
        await _rig.PutBackAsync(newest, isUndo: true); // Nothing to do, so its line only leaves, with no undo of its own.
        Assert.False((await _rig.PlanAsync(older, isUndo: true)).Value.PutBackSince);
        Assert.True((await _rig.PutBackAsync(older, isUndo: true)).IsSuccess);
        Assert.Equal("quick 2", _rig.Saves[Quick]);
    }

    [Fact]
    public async Task History_OnePutBackByHand_SaysItsTime()
    {
        var before = await PutBackOneSaveAsync();

        await _rig.PutBackAsync(before);

        var byHand = (await _rig.HistoryAsync()).Changes.Single(c => c.BeforeFile != before);
        Assert.False(byHand.IsBackToBefore); // It says its time.
        Assert.Equal(SaveBackupNames.MadeAt(before), byHand.SavesFrom);
    }

    /// <summary>Told from what was left of the other put-back, one put back by hand turned into an undo with no date.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task History_OnePutBackByHand_StillSaysItsTime_OnceTheOtherIsUndoneOrGone(bool undone)
    {
        var before = await PutBackOneSaveAsync();
        await _rig.PutBackAsync(before);
        var byHand = (await _rig.HistoryAsync()).Changes.Single(c => c.BeforeFile != before).BeforeFile;

        if (undone)
        {
            Assert.True((await _rig.PutBackAsync(before, isUndo: true)).IsSuccess);
        }
        else
        {
            _rig.FileSystem.File.Delete(Path.Combine(_rig.BackupsFolder, before));
        }

        var row = Assert.Single((await _rig.HistoryAsync()).Changes);
        Assert.Equal((byHand, false), (row.BeforeFile, row.IsBackToBefore));
        Assert.Equal(SaveBackupNames.MadeAt(before), row.SavesFrom);
    }

    [Fact]
    public async Task History_AnUndo_IsCalledTheSavesYouHadBefore()
    {
        var before = await PutBackOneSaveAsync();

        Assert.True((await _rig.PutBackAsync(before, isUndo: true)).IsSuccess);

        Assert.True(Assert.Single((await _rig.HistoryAsync()).Changes).IsBackToBefore);
    }

    [Fact]
    public async Task Undo_WithNothingToDo_NeedsNoRoom()
    {
        var before = await PutBackOneSaveAsync();
        _rig.Play((Quick, "quick 2")); // As it was, by the player.
        _rig.Space.Free[Characters] = 0;
        _rig.Space.Free[_rig.BackupsFolder] = 0;

        Assert.True((await _rig.PutBackAsync(before, isUndo: true)).IsSuccess);

        Assert.Empty((await _rig.HistoryAsync()).Changes);
    }

    // Quick 1 backed up, quick 2 played, quick 1 put back. Returns the backup taken first, which holds quick 2.
    private async Task<string> PutBackOneSaveAsync()
    {
        _rig.Play((Quick, "quick 1"));
        var backup = await _rig.BackUpAsync();
        _rig.Play((Quick, "quick 2"));
        Assert.True((await _rig.PutBackAsync(backup)).IsSuccess);
        return Assert.Single((await _rig.HistoryAsync()).Changes).BeforeFile;
    }

    private string[] Backups() => [.. _rig.FileSystem.Directory.GetFiles(_rig.BackupsFolder, "*.zip").Order(StringComparer.Ordinal)];

    /// <summary>As when DAORework is killed there: nothing after it runs.</summary>
    private sealed class StoppedException : Exception;

    private sealed class StoppableJournals(FileSavesPutBackJournalStore inner) : ISavesPutBackJournalStore
    {
        public bool StopsAtStart { get; set; }

        public bool StopsAtEnd { get; set; }

        public Task<bool> TryStartAsync(string profileName, SavesPutBackJournal journal, CancellationToken cancellationToken = default) =>
            StopsAtStart ? throw new StoppedException() : inner.TryStartAsync(profileName, journal, cancellationToken);

        public Task<IReadOnlyList<SavesPutBackNote>> ListAsync(CancellationToken cancellationToken = default) => inner.ListAsync(cancellationToken);

        public Task EndAsync(string profileName, string? undone, CancellationToken cancellationToken = default) =>
            StopsAtEnd ? throw new StoppedException() : inner.EndAsync(profileName, undone, cancellationToken);

        public Task<IReadOnlySet<string>> ListUndoneAsync(string profileName, CancellationToken cancellationToken = default) => inner.ListUndoneAsync(profileName, cancellationToken);

        public Task SetAsideAsync(string profileName, CancellationToken cancellationToken = default) => inner.SetAsideAsync(profileName, cancellationToken);
    }
}
