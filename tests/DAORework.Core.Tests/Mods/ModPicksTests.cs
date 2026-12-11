using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Planning;
using Xunit;

namespace DAORework.Core.Tests.Mods;

/// <summary>Which copies of a mod with options go into the game (ADR-0053 §3 to §6). The mods are made up.</summary>
public sealed class ModPicksTests
{
    private static readonly LibraryMod _weapons = Mods.Override(
        "weapons", "rules/Vanilla/rules.ncs", "rules/Tweaks/rules.ncs", "talent/Vanilla/talent.ncs", "talent/Tweaks/talent.ncs", "icons/sword.dds");

    [Fact]
    public void TurningOn_WithNoPick_AsksForEachChoice_AndLeavesTheModAsItIs()
    {
        var picked = ModPicks.Apply(DeploymentRecord.Empty, [_weapons], [], turningOn: true);

        Assert.Equal(["rules.ncs", "talent.ncs"], picked.Choices.Select(c => c.Choice.Key));
        Assert.All(picked.Choices, c => Assert.Null(c.Picked));
        Assert.Same(_weapons, Assert.Single(picked.Mods));
        Assert.Empty(picked.Picks);
    }

    [Fact]
    public void APick_KeepsOnlyThatFoldersCopies_AndEveryOtherFile()
    {
        var picked = ModPicks.Apply(DeploymentRecord.Empty, [_weapons], [Pick("rules.ncs", "rules/Tweaks"), Pick("talent.ncs", "talent/Vanilla")], turningOn: true);

        Assert.Equal(["rules/Tweaks/rules.ncs", "talent/Vanilla/talent.ncs", "icons/sword.dds"], Assert.Single(picked.Mods).Files.Select(f => f.RelativePath));
        Assert.Equal(["rules/Tweaks", "talent/Vanilla"], picked.Choices.Select(c => c.Picked));
        Assert.Equal(2, picked.Picks.Count);
    }

    [Fact]
    public void ANameThePickedFolderHasNot_KeepsEveryCopy()
    {
        var mod = Mods.Override("robe", "robe/Plain/robe_d.dds", "robe/Plain/robe_n.dds", "robe/Feathers/robe_d.dds");

        var picked = ModPicks.Apply(DeploymentRecord.Empty, [mod], [new ModPick("robe", "robe_d.dds", "robe/Feathers")], turningOn: true);

        Assert.Equal(["robe/Plain/robe_n.dds", "robe/Feathers/robe_d.dds"], Assert.Single(picked.Mods).Files.Select(f => f.RelativePath));
    }

    [Fact]
    public void APickKeptWhileTheModWasOff_IsUsedAgain()
    {
        var record = DeploymentRecord.Empty with { Picks = [Pick("rules.ncs", "rules/Vanilla"), Pick("talent.ncs", "talent/Tweaks")] };

        var picked = ModPicks.Apply(record, [_weapons], [], turningOn: true);

        Assert.Equal(["rules/Vanilla", "talent/Tweaks"], picked.Choices.Select(c => c.Picked));
        Assert.Equal(3, Assert.Single(picked.Mods).Files.Count);
    }

    [Fact]
    public void AModAlreadyOn_KeepsTheOptionItPlaced_AndAsksNothing()
    {
        var record = new DeploymentRecord(
            ["weapons"],
            [Placed("rules/Tweaks/rules.ncs"), Placed("talent/Tweaks/talent.ncs"), Placed("icons/sword.dds")],
            []);

        var picked = ModPicks.Apply(record, [_weapons], [], turningOn: true);

        Assert.Empty(picked.Choices);
        Assert.Equal(["rules/Tweaks", "talent/Tweaks"], picked.Picks.Select(p => p.Option));
    }

    [Fact]
    public void ChangingTheOptions_OfAModAlreadyOn_ShowsItsChoices_WithWhatItHas()
    {
        var record = new DeploymentRecord(
            ["weapons"],
            [Placed("rules/Tweaks/rules.ncs"), Placed("talent/Tweaks/talent.ncs"), Placed("icons/sword.dds")],
            []);

        var shown = ModPicks.Apply(record, [_weapons], [], turningOn: true, choosing: ["WEAPONS"]);
        var changed = ModPicks.Apply(record, [_weapons], [Pick("rules.ncs", "rules/Vanilla")], turningOn: true, choosing: ["weapons"]);

        Assert.Equal(["rules/Tweaks", "talent/Tweaks"], shown.Choices.Select(c => c.Picked));
        Assert.Equal(["rules/Vanilla/rules.ncs", "talent/Tweaks/talent.ncs", "icons/sword.dds"], Assert.Single(changed.Mods).Files.Select(f => f.RelativePath));
        Assert.Equal(["rules/Vanilla", "talent/Tweaks"], changed.Picks.Select(p => p.Option));
    }

    [Fact]
    public void NotTurningOn_WithNoPick_KeepsEveryCopy_AndAsksNothing()
    {
        var picked = ModPicks.Apply(DeploymentRecord.Empty, [_weapons], [], turningOn: false);

        Assert.Empty(picked.Choices);
        Assert.Same(_weapons, Assert.Single(picked.Mods));
    }

    [Fact]
    public void OtherModsPicks_AreKept_AndAnUnknownOptionIsNoPick()
    {
        var other = new ModPick("robe", "robe_d.dds", "robe/Plain");
        var record = DeploymentRecord.Empty with { Picks = [other] };

        var picked = ModPicks.Apply(record, [_weapons], [Pick("rules.ncs", "rules/Gone")], turningOn: true);

        Assert.Equal([other], picked.Picks);
        Assert.Null(picked.Choices[0].Picked);
    }

    private static ModPick Pick(string choice, string option) => new("weapons", choice, option);

    private static RecordedFile Placed(string relative) => new($"packages/core/override/DAORework/weapons/{relative}", relative, "weapons");
}
