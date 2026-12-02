using DAORework.Core.Mods.Library;
using Xunit;

namespace DAORework.Core.Tests.Mods;

public sealed class RemoveOneModTests
{
    private const string Here = "here";
    private const string There = "there";

    private static readonly LibraryEntry _hair = new(
        new LibraryMod("hair", "Long Hair", ModKind.Override, [new LibraryModFile("hair.dds", 10, "aa"), new LibraryModFile("hair.mmh", 5, "bb")]),
        "Long Hair.zip",
        "sha",
        DateTimeOffset.UnixEpoch);

    [Fact]
    public void Plan_NothingOn_ChangesNothingInTheGame_AndCountsTheSpace()
    {
        var plan = RemoveOneMod.Plan(_hair, Here, [new FolderMods(Here, ["other"], false)], [], []);

        Assert.Equal(15, plan.BytesFreed);
        Assert.Null(plan.TurnedOffOrder);
        Assert.Empty(plan.Problems);
    }

    [Fact]
    public void Plan_OnInTheSelectedFolder_TurnsItOffAndKeepsTheRestInOrder()
    {
        var plan = RemoveOneMod.Plan(_hair, Here, [new FolderMods(Here, ["a", "HAIR", "b"], false)], [], []);

        Assert.Equal(["a", "b"], plan.TurnedOffOrder);
        Assert.Empty(plan.Problems);
    }

    [Fact]
    public void Plan_TheOnlyModOn_TurnsEverythingOff()
    {
        Assert.Equal([], RemoveOneMod.Plan(_hair, Here, [new FolderMods(Here, ["hair"], false)], [], []).TurnedOffOrder);
    }

    [Fact]
    public void Plan_OnInAnotherFolder_StopsIt_AndNamesTheFolder()
    {
        var plan = RemoveOneMod.Plan(_hair, Here, [new FolderMods(Here, [], false), new FolderMods(There, ["hair"], false)], [], []);

        Assert.Contains(There, Assert.Single(plan.Problems).Title, StringComparison.Ordinal);
    }

    [Fact]
    public void Plan_NoFolderSelected_OnAnywhereStopsIt_AndNothingIsTurnedOff()
    {
        var plan = RemoveOneMod.Plan(_hair, null, [new FolderMods(There, ["hair"], false)], [], []);

        Assert.Single(plan.Problems);
        Assert.Null(plan.TurnedOffOrder);
    }

    [Fact]
    public void Plan_AChangeThatDidNotFinish_StopsIt()
    {
        var plan = RemoveOneMod.Plan(_hair, Here, [new FolderMods(There, [], true)], [], []);

        Assert.Contains("didn't finish", Assert.Single(plan.Problems).Title, StringComparison.Ordinal);
    }

    [Fact]
    public void Plan_OnInsideTheGame_StopsIt_ByName()
    {
        var plan = RemoveOneMod.Plan(_hair, Here, [new FolderMods(Here, [], false)], ["Hair"], []);

        var problem = Assert.Single(plan.Problems);
        Assert.Equal("Long Hair runs inside the game and is on.", problem.Title);
        Assert.Equal("Turn it off first, then remove it.", problem.WhatToDo);
    }

    [Fact]
    public void Plan_PartOfASearchForTheProblemMod_StopsIt()
    {
        var plan = RemoveOneMod.Plan(_hair, Here, [new FolderMods(Here, [], false)], [], ["HAIR"]);

        var problem = Assert.Single(plan.Problems);
        Assert.Equal("You're finding the problem mod, and Long Hair is part of it.", problem.Title);
        Assert.Null(plan.TurnedOffOrder);
    }
}
