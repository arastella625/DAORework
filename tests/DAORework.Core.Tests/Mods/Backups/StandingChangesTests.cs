using DAORework.Core.Mods.Backups;
using DAORework.Core.Mods.Planning;
using Xunit;

namespace DAORework.Core.Tests.Mods.Backups;

/// <summary>Which changes still stand (P2.6-70): the chain from the record through each backup's own previous record.</summary>
public sealed class StandingChangesTests
{
    private static readonly DeploymentBackup _b0 = Backup("b0", DeploymentRecord.Empty);
    private static readonly DeploymentBackup _b1 = Backup("b1", Record("b0"));

    [Fact]
    public void EveryChangeThatStands_IsKept_NewestFirst()
    {
        var b2 = Backup("b2", Record("b1"));

        Assert.Equal([b2, _b1, _b0], StandingChanges.Of([b2, _b1, _b0], Record("B2"))); // Ids are compared as the store names them.
    }

    [Fact]
    public void AnUndoneChange_StaysOut_OnceANewerOneIsMade()
    {
        var undone = Backup("b2", Record("b1"));
        var undoneToo = Backup("b3", Record("b1"));
        var newer = Backup("b4", Record("b1"));

        Assert.Equal([newer, _b1, _b0], StandingChanges.Of([newer, undoneToo, undone, _b1, _b0], Record("b4")));
    }

    [Fact]
    public void ChangesUndoneBetweenOthers_StayOut_HoweverLongAgo()
    {
        var undone = Backup("b1x", Record("b0"));
        var b2 = Backup("b2", Record("b1"));
        var undoneLater = Backup("b2x", Record("b2"));
        var b3 = Backup("b3", Record("b2"));

        Assert.Equal([b3, b2, _b1, _b0], StandingChanges.Of([b3, undoneLater, b2, _b1, undone, _b0], Record("b3")));
    }

    [Fact]
    public void ChangesUndoneBackToTheStart_StayOut_OnceANewerOneIsMade()
    {
        var newer = Backup("b2", DeploymentRecord.Empty);

        Assert.Equal([newer], StandingChanges.Of([newer, _b1, _b0], Record("b2")));
        Assert.Empty(StandingChanges.Of([_b1, _b0], DeploymentRecord.Empty));
    }

    [Fact]
    public void ARecordFromBeforeItNamedItsBackup_KeepsEveryOlderOne()
    {
        var old = Backup("old", null);
        var older = Backup("older", null);
        var first = Backup("b2", Record(null));
        var undone = Backup("b2x", Record("b2"));

        Assert.Equal([first, old, older], StandingChanges.Of([undone, first, old, older], Record("b2")));
        Assert.Equal([old, older], StandingChanges.Of([old, older], Record("old"))); // A backup that kept no record at all.
        Assert.Equal([old, older], StandingChanges.Of([old, older], Record(null)));
    }

    [Fact]
    public void ABackupThatsGone_EndsTheChain()
    {
        var b2 = Backup("b2", Record("b1"));

        Assert.Equal([b2], StandingChanges.Of([b2, _b0], Record("b2")));
    }

    [Fact]
    public void WithTheClockSetBack_TheChainIsStillFollowed()
    {
        var b2 = Backup("b2", Record("b1"));

        Assert.Equal([b2, _b1, _b0], StandingChanges.Of([_b1, _b0, b2], Record("b2")));
    }

    [Fact]
    public void WithNoRecord_OrOneWhoseBackupIsGone_AllAreKept()
    {
        Assert.Equal([_b1, _b0], StandingChanges.Of([_b1, _b0], null));
        Assert.Equal([_b1, _b0], StandingChanges.Of([_b1, _b0], Record("b9")));
    }

    private static DeploymentRecord Record(string? backupId) => new(["a"], [], []) { BackupId = backupId };

    private static DeploymentBackup Backup(string id, DeploymentRecord? previous) =>
        new(id, DateTimeOffset.UnixEpoch, "C:/Docs", []) { PreviousRecord = previous };
}
