using DAORework.Core.Mods.Planning;
using Xunit;

namespace DAORework.Core.Tests.Mods;

/// <summary>A plan for a mod with options (ADR-0053 §5): it waits for each pick, and the record keeps them.</summary>
public sealed class OptionPlanTests
{
    private static readonly Core.Mods.Library.LibraryMod _weapons = Mods.Override("weapons", "rules/Vanilla/rules.ncs", "rules/Tweaks/rules.ncs");

    [Fact]
    public void AChoiceWithNoPick_StopsThePlan_ButOffersNoLeavingOut()
    {
        var picked = ModPicks.Apply(DeploymentRecord.Empty, [_weapons], [], turningOn: true);

        var plan = Plan(DeploymentRecord.Empty, picked);

        var blocker = Assert.Single(plan.Blockers);
        Assert.Equal(PlanBlockerKind.OptionNotPicked, blocker.Kind);
        Assert.Equal("weapons comes with options. Pick one for rules: Tweaks, Vanilla. On the command line: --option \"weapons:rules=<option>\"", blocker.Message);
        Assert.Empty(blocker.LeaveOutModIds);
        Assert.Equal(new PlanProblem("weapons comes with options.", "Pick one for each choice below."), Assert.Single(PlanProblems.For(plan, id => id)));
        Assert.Single(plan.Choices);
    }

    [Fact]
    public void APickedPlan_CopiesOnlyThePick_AndTheRecordKeepsIt()
    {
        var picked = ModPicks.Apply(DeploymentRecord.Empty, [_weapons], [new ModPick("weapons", "rules.ncs", "rules/Tweaks")], turningOn: true);

        var plan = Plan(DeploymentRecord.Empty, picked);

        Assert.False(plan.IsBlocked);
        Assert.Equal("packages/core/override/DAORework/weapons/rules/Tweaks/rules.ncs", Assert.Single(plan.Operations).TargetPath);
        Assert.Equal("rules/Tweaks", Assert.Single(plan.NextRecord.Picks).Option);
    }

    [Fact]
    public void APlanMadeWithoutPicks_KeepsTheRecordsPicks()
    {
        var current = DeploymentRecord.Empty with { Picks = [new ModPick("robe", "robe.dds", "robe/Plain")] };

        var plan = ModActivationPlanner.Plan(new PlanInput(current, [], [], new Dictionary<string, string>(), [])).Value;

        Assert.Equal(current.Picks, plan.NextRecord.Picks);
    }

    private static ModActivationPlan Plan(DeploymentRecord current, PickedMods picked) =>
        ModActivationPlanner.Plan(new PlanInput(current, picked.Mods, [], new Dictionary<string, string>(), []) { Picks = picked.Picks, Choices = picked.Choices }).Value;
}
