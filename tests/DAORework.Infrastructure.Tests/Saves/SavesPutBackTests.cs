using DAORework.Application.Saves;
using DAORework.Core.Diagnostics;
using DAORework.Core.Saves;
using Xunit;
using static DAORework.Infrastructure.Tests.Saves.PutBackRig;

namespace DAORework.Infrastructure.Tests.Saves;

/// <summary>Putting a backup's saves back, and undoing it, from the click to the bytes on the disk (ADR-0068).</summary>
public sealed class SavesPutBackTests : IDisposable
{
    private readonly PutBackRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task PutBack_BringsBackEverySaveInIt_AndLeavesTheOthers()
    {
        var (backup, _) = await PlayedOnAsync();

        var done = await _rig.PutBackAsync(backup);

        Assert.True(done.IsSuccess, done.Error?.Message);
        Assert.Equal(new Dictionary<string, string> { [Quick] = "quick 1", [Slot1] = "slot 1", [Slot2] = "slot 2", [Slot9] = "slot 9" }, _rig.Saves);
        Assert.False((await _rig.HistoryAsync()).IsUnfinished);
    }

    [Fact]
    public async Task Undo_GivesBackExactlyWhatThereWas_AndCanBeUndoneToo()
    {
        var (backup, before) = await PlayedOnAsync();
        await _rig.PutBackAsync(backup);
        var after = _rig.Saves;
        var change = Assert.Single((await _rig.HistoryAsync()).Changes);
        Assert.True(change.CanUndo);
        Assert.Equal(SaveBackupNames.MadeAt(backup), change.SavesFrom);

        Assert.True((await _rig.PutBackAsync(change.BeforeFile, isUndo: true)).IsSuccess);

        Assert.Equal(before, _rig.Saves);
        Assert.False(_rig.FileSystem.Directory.Exists(Path.GetDirectoryName(_rig.PathOf(Slot2))));

        var undone = (await _rig.HistoryAsync()).Changes[0];
        Assert.True((await _rig.PutBackAsync(undone.BeforeFile, isUndo: true)).IsSuccess);
        Assert.Equal(after, _rig.Saves);
    }

    [Fact]
    public async Task Undo_WithNoSavesBefore_AsOnANewPc_EmptiesTheFolderAgain()
    {
        _rig.Play((Slot1, "slot 1"));
        var backup = await _rig.BackUpAsync();
        _rig.FileSystem.Directory.Delete(Characters, recursive: true);

        Assert.True((await _rig.PutBackAsync(backup)).IsSuccess);
        Assert.Equal("slot 1", _rig.Saves[Slot1]);

        Assert.True((await _rig.PutBackAsync((await _rig.HistoryAsync()).Changes[0].BeforeFile, isUndo: true)).IsSuccess);
        Assert.Empty(_rig.Saves);
    }

    [Fact]
    public async Task Undo_ASavePlayedOverSince_IsKept_AndTheAnswerSaysSo()
    {
        var (backup, _) = await PlayedOnAsync();
        await _rig.PutBackAsync(backup);
        _rig.Play((Slot2, "played since"));

        var undone = await _rig.PutBackAsync((await _rig.HistoryAsync()).Changes[0].BeforeFile, isUndo: true);

        Assert.Equal([Slot2], undone.Value.SavedSince.Select(f => f.Path));
        Assert.Equal("played since", _rig.Saves[Slot2]);
        Assert.Equal("quick 2", _rig.Saves[Quick]);
    }

    [Fact]
    public async Task Undo_OnceTheBackupTheSavesCameFromIsGone_IsNotOffered_AndRefused()
    {
        var (backup, _) = await PlayedOnAsync();
        await _rig.PutBackAsync(backup);
        var after = _rig.Saves;
        _rig.FileSystem.File.Delete(Path.Combine(_rig.BackupsFolder, backup));

        var change = Assert.Single((await _rig.HistoryAsync()).Changes);

        Assert.False(change.CanUndo);
        Assert.Equal(DiagnosticCodes.SavePutBackFailed, (await _rig.PlanAsync(change.BeforeFile, isUndo: true)).Error?.Code);
        Assert.Equal(after, _rig.Saves);
    }

    [Fact]
    public async Task PutBack_ASaveKeepsWhenItWasSaved_SoItIsntCountedAsNotBackedUp()
    {
        var (backup, _) = await PlayedOnAsync();
        await _rig.PutBackAsync(backup);

        var count = (await _rig.Get<CountSavesNotBackedUp>().ExecuteAsync(new ListSaveBackupsRequest(Profile))).Value;

        Assert.Equal(0, count.NotBackedUp);
        Assert.True(count.NewestIsBeforePutBack);
        Assert.Equal(new DateTime(2026, 9, 1, 18, 1, 0, DateTimeKind.Utc), _rig.FileSystem.File.GetLastWriteTimeUtc(_rig.PathOf(Quick)));
    }

    [Fact]
    public async Task PutBack_SavesTheSameAlready_WritesNothing_AndMakesNoBackup()
    {
        _rig.Play((Slot1, "slot 1"));
        var backup = await _rig.BackUpAsync();

        var plan = (await _rig.PlanAsync(backup)).Value;
        Assert.True(plan.IsEmpty);
        Assert.True((await _rig.RunAsync(plan)).IsSuccess);

        Assert.Empty((await _rig.HistoryAsync()).Changes);
    }

    [Fact]
    public async Task PutBack_SavesChangedSinceThePreview_WritesNothing()
    {
        var (backup, _) = await PlayedOnAsync();
        var plan = (await _rig.PlanAsync(backup)).Value;
        _rig.Play((Quick, "quick 3"));
        var before = _rig.Saves;

        Assert.Equal(DiagnosticCodes.SavePutBackChanged, (await _rig.RunAsync(plan)).Error?.Code);

        await AssertNothingHappenedAsync(before);
    }

    [Fact]
    public async Task PutBack_TheGameIsOpen_WritesNothing_AndMakesNoBackup()
    {
        var (backup, before) = await PlayedOnAsync();
        var plan = (await _rig.PlanAsync(backup)).Value;
        _rig.Game.ClosedFor = 0;

        Assert.Equal(DiagnosticCodes.SavePutBackGameRunning, (await _rig.RunAsync(plan)).Error?.Code);

        await AssertNothingHappenedAsync(before);
    }

    [Fact]
    public async Task PutBack_TheGameOpensDuringTheBackup_NeverStarts_AndLeavesNoEntryInHistory()
    {
        var (backup, before) = await PlayedOnAsync();
        var plan = (await _rig.PlanAsync(backup)).Value;
        _rig.Game.ClosedFor = 1; // Closed at the click, open before the note is written.

        Assert.Equal(DiagnosticCodes.SavePutBackGameRunning, (await _rig.RunAsync(plan)).Error?.Code);

        await AssertNothingHappenedAsync(before);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PutBack_NoRoomOnEitherDrive_IsRefusedAtThePreview(bool onTheSavesDrive)
    {
        var (backup, before) = await PlayedOnAsync();
        _rig.Space.Free[Characters] = onTheSavesDrive ? 20 : 10_000;
        _rig.Space.Free[_rig.BackupsFolder] = onTheSavesDrive ? 10_000 : 20;

        Assert.Equal(DiagnosticCodes.SavePutBackFailed, (await _rig.PlanAsync(backup)).Error?.Code);

        await AssertNothingHappenedAsync(before);
    }

    [Fact]
    public async Task PutBack_TodaysSavesHoldAProgram_NeverStarts_AsUndoWouldBeRefused()
    {
        var (backup, _) = await PlayedOnAsync();
        _rig.Play(("Lyra/helper.exe", "MZ"));
        var before = _rig.Saves;

        Assert.Equal(DiagnosticCodes.SaveBackupUnsafeEntry, (await _rig.PutBackAsync(backup)).Error?.Code);

        await AssertNothingHappenedAsync(before);
    }

    [Fact]
    public async Task Plan_AProfileThatDoesntLeadToAFullPath_IsRefused()
    {
        var (backup, _) = await PlayedOnAsync();
        _rig.SaveProfile("Dragon Age");

        Assert.Equal(DiagnosticCodes.SavePutBackFailed, (await _rig.PlanAsync(backup)).Error?.Code);
    }

    [Fact]
    public async Task PutBack_SaysHowFarItHasGot()
    {
        var (backup, _) = await PlayedOnAsync();
        var plan = (await _rig.PlanAsync(backup)).Value;
        var said = new Progress();

        await _rig.Get<PutSavesBack>().ExecuteAsync(new PutSavesBackRequest(Profile, plan) { Progress = said });

        Assert.Equal(["1 of 2", "2 of 2"], said.Said);
    }

    // A backup, then a game that saved over the quick save, made a new slot and deleted another.
    private async Task<(string Backup, IReadOnlyDictionary<string, string> Before)> PlayedOnAsync()
    {
        _rig.Play((Quick, "quick 1"), (Slot1, "slot 1"), (Slot2, "slot 2"));
        var backup = await _rig.BackUpAsync();
        _rig.Play((Quick, "quick 2"), (Slot9, "slot 9"));
        _rig.FileSystem.Directory.Delete(Path.GetDirectoryName(_rig.PathOf(Slot2))!, recursive: true); // A save is in a folder.
        return (backup, _rig.Saves);
    }

    private async Task AssertNothingHappenedAsync(IReadOnlyDictionary<string, string> before)
    {
        Assert.Equal(before, _rig.Saves);
        var history = await _rig.HistoryAsync();
        Assert.Empty(history.Changes);
        Assert.False(history.IsUnfinished);
    }

    private sealed class Progress : IProgress<Core.Mods.Apply.ChangeSteps>
    {
        public List<string> Said { get; } = [];

        public void Report(Core.Mods.Apply.ChangeSteps value) => Said.Add($"{value.Done} of {value.Total}");
    }
}
