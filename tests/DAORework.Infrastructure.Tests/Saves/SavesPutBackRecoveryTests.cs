using DAORework.Application.Saves;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Apply;
using DAORework.Core.Saves;
using Xunit;
using static DAORework.Infrastructure.Tests.Saves.PutBackRig;

namespace DAORework.Infrastructure.Tests.Saves;

/// <summary>A put-back that stopped after any of its files settles both ways (ADR-0068 §3). The game opening is what stops it here; the fault-injection gate kills the process instead.</summary>
public sealed class SavesPutBackRecoveryTests : IDisposable
{
    private const int AsksBeforeTheFirstFile = 2; // At the click, and before the note.

    private static readonly Dictionary<string, string> _before = new() { [Quick] = "quick 2", [Slot1] = "slot 1 b", [Slot9] = "slot 9" };
    private static readonly Dictionary<string, string> _after = new() { [Quick] = "quick 1", [Slot1] = "slot 1", [Slot2] = "slot 2", [Slot9] = "slot 9" };

    private readonly PutBackRig _rig = new();

    public static TheoryData<int, RecoveryChoice> EveryStop()
    {
        var stops = new TheoryData<int, RecoveryChoice>();
        for (var files = 0; files < 3; files++)
        {
            stops.Add(files, RecoveryChoice.Finish);
            stops.Add(files, RecoveryChoice.RollBack);
        }

        return stops;
    }

    public void Dispose() => _rig.Dispose();

    [Theory]
    [MemberData(nameof(EveryStop))]
    public async Task Stopped_AfterAnyFile_SettlesToExactlyWhatWasChosen(int files, RecoveryChoice choice)
    {
        await StopAfterAsync(files);
        Leftover(Slot1);

        Assert.True((await _rig.RecoverAsync(choice)).IsSuccess);

        Assert.Equal(choice == RecoveryChoice.Finish ? _after : _before, _rig.Saves);
        Assert.False((await _rig.HistoryAsync()).IsUnfinished);
    }

    [Theory]
    [MemberData(nameof(EveryStop))]
    public async Task AnUndoThatStopped_SettlesBothWaysToo(int files, RecoveryChoice choice)
    {
        await PlayedOnAndPutBackAsync();
        var undo = (await _rig.PlanAsync((await _rig.HistoryAsync()).Changes[0].BeforeFile, isUndo: true)).Value;
        _rig.Game.ClosedFor = AsksBeforeTheFirstFile + files;
        Assert.False((await _rig.RunAsync(undo)).IsSuccess);
        _rig.Game.ClosedFor = null;

        Assert.True((await _rig.RecoverAsync(choice)).IsSuccess);

        Assert.Equal(choice == RecoveryChoice.Finish ? _before : _after, _rig.Saves);
    }

    [Fact]
    public async Task Stopped_SaysSo_AndRefusesEverythingElse()
    {
        var backup = await StopAfterAsync(1);
        var stopped = _rig.Saves;

        Assert.True((await _rig.HistoryAsync()).IsUnfinished);
        Assert.Equal(DiagnosticCodes.SavePutBackUnfinished, (await _rig.PlanAsync(backup)).Error?.Code);
        Assert.Equal(DiagnosticCodes.SavePutBackUnfinished, (await _rig.RunAsync(new SavesPutBackPlan { BackupFile = backup, MadeAtUtc = _rig.Clock.GetUtcNow() })).Error?.Code);
        var backingUp = await _rig.Get<BackupSaves>().ExecuteAsync(new BackupSavesRequest(Profile, SaveBackupRetention.DefaultKeepLatest));
        Assert.Equal(DiagnosticCodes.SavePutBackUnfinished, backingUp.Error?.Code);
        Assert.Equal(stopped, _rig.Saves);
    }

    [Theory]
    [InlineData(RecoveryChoice.Finish)]
    [InlineData(RecoveryChoice.RollBack)]
    public async Task Recover_WhileTheGameIsOpen_WritesNothing_AndStaysUnfinished(RecoveryChoice choice)
    {
        await StopAfterAsync(1);
        var stopped = _rig.Saves;
        _rig.Game.ClosedFor = 0;

        Assert.Equal(DiagnosticCodes.SavePutBackGameRunning, (await _rig.RecoverAsync(choice)).Error?.Code);

        Assert.Equal(stopped, _rig.Saves);
        Assert.True((await _rig.HistoryAsync()).IsUnfinished);
    }

    [Theory]
    [InlineData(RecoveryChoice.Finish)]
    [InlineData(RecoveryChoice.RollBack)]
    public async Task Recover_ASaveMadeSinceItStopped_IsKept_AsItIsInNoBackup(RecoveryChoice choice)
    {
        await StopAfterAsync(1);
        _rig.Play((Quick, "played since"));

        var settled = await _rig.RecoverAsync(choice);

        Assert.Equal([Quick], settled.Value.SavedSince.Select(f => f.Path));
        Assert.Equal("played since", _rig.Saves[Quick]);
        Assert.False((await _rig.HistoryAsync()).IsUnfinished);
    }

    [Fact]
    public async Task GoBack_WhenTheOtherBackupIsGone_StillBringsTheSavesBack_AndDeletesNothing()
    {
        var backup = await StopAfterAsync(3);
        _rig.FileSystem.File.Delete(Path.Combine(_rig.BackupsFolder, backup));

        Assert.True((await _rig.RecoverAsync(RecoveryChoice.RollBack)).IsSuccess);

        Assert.Equal(new Dictionary<string, string>(_before) { [Slot2] = "slot 2" }, _rig.Saves);
    }

    [Fact]
    public async Task Recover_WithNothingUnfinished_SaysSo()
    {
        await PlayedOnAndPutBackAsync();

        Assert.Equal(DiagnosticCodes.SavePutBackUnfinished, (await _rig.RecoverAsync(RecoveryChoice.Finish)).Error?.Code);
        Assert.Equal(_after, _rig.Saves);
    }

    private async Task<string> PlayedOnAsync()
    {
        _rig.Play((Quick, "quick 1"), (Slot1, "slot 1"), (Slot2, "slot 2"));
        var backup = await _rig.BackUpAsync();
        _rig.FileSystem.Directory.Delete(Path.GetDirectoryName(_rig.PathOf(Slot2))!, recursive: true); // A save is in a folder.
        _rig.Play((Quick, "quick 2"), (Slot1, "slot 1 b"), (Slot9, "slot 9"));
        return backup;
    }

    private async Task PlayedOnAndPutBackAsync() => Assert.True((await _rig.PutBackAsync(await PlayedOnAsync())).IsSuccess);

    // With all three files in place, it is the note that couldn't be deleted: written again here, as if it hadn't been.
    private async Task<string> StopAfterAsync(int files)
    {
        var backup = await PlayedOnAsync();
        var plan = (await _rig.PlanAsync(backup)).Value;
        Assert.Equal(3, plan.Writes.Count);
        _rig.Game.ClosedFor = files < 3 ? AsksBeforeTheFirstFile + files : null;
        var result = await _rig.RunAsync(plan);
        _rig.Game.ClosedFor = null;
        if (files < 3)
        {
            Assert.Equal(DiagnosticCodes.SavePutBackGameRunning, result.Error?.Code);
        }
        else
        {
            var before = (await _rig.HistoryAsync()).Changes[0].BeforeFile;
            await _rig.Get<Application.Abstractions.ISavesPutBackJournalStore>().TryStartAsync(Profile, new SavesPutBackJournal(backup, before, IsUndo: false));
        }

        return backup;
    }

    private void Leftover(string save) =>
        _rig.FileSystem.AddFile(_rig.PathOf(save) + SaveBackupEntryRules.UnfinishedSuffix, new System.IO.Abstractions.TestingHelpers.MockFileData("half"));
}
