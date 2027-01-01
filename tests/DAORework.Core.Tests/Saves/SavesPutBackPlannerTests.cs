using DAORework.Core.Saves;
using Xunit;

namespace DAORework.Core.Tests.Saves;

public sealed class SavesPutBackPlannerTests
{
    private const string BackupFile = "20260901-180500-000-ab12.zip";
    private const string Quick = "Lyra/Saves/QuickSave/QuickSave.das";
    private const string Slot = "Lyra/Saves/Slot_4/Slot_4.das";
    private const string Later = "Lyra/Saves/Slot_9/Slot_9.das";

    private static readonly DateTimeOffset _made = new(2026, 9, 1, 18, 5, 0, TimeSpan.Zero);

    [Fact]
    public void Plan_WritesWhatDiffersOrIsMissing_LeavesWhatIsTheSame_AndKeepsWhatTheBackupLacks()
    {
        var plan = SavesPutBackPlanner.Plan(Backup((Quick, "old"), (Slot, "same"), ("Lyra/a.dds", "gone")), [Now(Quick, "new"), Now(Slot, "SAME"), Now(Later, null)]);

        Assert.Equal([("Lyra/a.dds", null), (Quick, "new")], plan.Writes.Select(f => (f.Path, f.ReplacesSha256)));
        Assert.Equal([Later], plan.Stays.Select(f => f.Path));
        Assert.Empty(plan.Removals);
        Assert.False(plan.IsEmpty);
    }

    [Fact]
    public void Plan_AFileThatDiffersOnlyByCase_IsTheSamePlace()
    {
        var plan = SavesPutBackPlanner.Plan(Backup((Quick, "old")), [Now(Quick.ToUpperInvariant(), "new")]);

        Assert.Equal("new", Assert.Single(plan.Writes).ReplacesSha256);
        Assert.Empty(plan.Stays);
    }

    [Fact]
    public void Plan_Undo_TakesAwayOnlyWhatIsStillThePutBacksOwnCopy()
    {
        var source = Backup((Quick, "mine")) with
        {
            IsUndo = true,
            Added = [Slot, Later, "Lyra/gone.das"],
            Copies = new Dictionary<string, string> { [Slot] = "copy", [Later] = "copy" },
        };

        var plan = SavesPutBackPlanner.Plan(source, [Now(Quick, "mine"), Now(Slot, "copy"), Now(Later, "played since")]);

        Assert.Empty(plan.Writes);
        Assert.Equal([new PutBackRemoval(Slot, "copy")], plan.Removals);
        Assert.Equal([Later], plan.SavedSince.Select(f => f.Path));
        Assert.Empty(plan.Stays);
    }

    [Fact]
    public void Plan_Undo_WithoutTheOtherBackup_TakesNothingAway()
    {
        var plan = SavesPutBackPlanner.Plan(Backup() with { IsUndo = true, Added = [Slot] }, [Now(Slot, "copy")]);

        Assert.True(plan.IsEmpty);
        Assert.Equal([Slot], plan.SavedSince.Select(f => f.Path));
    }

    [Fact]
    public void Plan_Settling_WritesOverOnlyWhatIsInTheOtherBackup()
    {
        var guard = new PutBackGuard(new Dictionary<string, string> { [Quick] = "before", [Slot] = "before" }, _made);

        var plan = SavesPutBackPlanner.Plan(Backup((Quick, "old"), (Slot, "old"), (Later, "old")), [Now(Quick, "before"), Now(Slot, "played since")], guard);

        Assert.Equal([Quick, Later], plan.Writes.Select(f => f.Path));
        Assert.Equal([Slot], plan.SavedSince.Select(f => f.Path));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Plan_Settling_WhenTheOtherBackupCantBeRead_KeepsWhatWasWrittenSinceItStarted(int secondsAfter, bool written)
    {
        var plan = SavesPutBackPlanner.Plan(Backup((Quick, "old")), [Now(Quick, "x") with { WrittenAtUtc = _made.AddSeconds(secondsAfter) }], new PutBackGuard(null, _made));

        Assert.Equal(written, plan.Writes.Count == 1);
        Assert.Equal(written, plan.SavedSince.Count == 0);
    }

    [Fact]
    public void IsSameAs_AnySaveChanged_IsAnotherPlan()
    {
        SavesPutBackPlan Plan(params TodaysSaveFile[] today) => SavesPutBackPlanner.Plan(Backup((Quick, "old")), today);
        var agreed = Plan(Now(Quick, "new"), Now(Later, null));

        Assert.True(agreed.IsSameAs(Plan(Now(Quick, "new"), Now(Later, null))));
        Assert.False(agreed.IsSameAs(Plan(Now(Quick, "newer"), Now(Later, null))));
        Assert.False(agreed.IsSameAs(Plan(Now(Quick, "new"))));
        Assert.False(agreed.IsSameAs(Plan(Now(Quick, "new"), Now(Later, null) with { WrittenAtUtc = _made.AddDays(1) })));
        Assert.False(agreed.IsSameAs(agreed with { BackupFile = "another.zip" }));
        Assert.False(agreed.IsSameAs(agreed with { IsUndo = true }));
    }

    private static PutBackSource Backup(params (string Path, string Sha256)[] files) => new(
        BackupFile,
        _made,
        [.. files.Select(f => new SaveBackupEntry(f.Path, 1, _made))],
        files.ToDictionary(f => f.Path, f => f.Sha256));

    private static TodaysSaveFile Now(string path, string? sha256) => new(path, _made, sha256);
}
