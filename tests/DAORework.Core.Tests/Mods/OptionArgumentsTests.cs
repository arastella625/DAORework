using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Planning;
using Xunit;

namespace DAORework.Core.Tests.Mods;

/// <summary><c>mods activate --option</c> (ADR-0053, P2.6-86), on made-up mods.</summary>
public sealed class OptionArgumentsTests
{
    private static readonly LibraryMod _weapons = Mods.Override("weapons", "rules/Vanilla/rules.ncs", "rules/Combat Tweaks/Full/rules.ncs", "talent/Vanilla/talent.ncs", "talent/Tweaks/talent.ncs");
    private static readonly LibraryMod _shields = Mods.Override("shields", "rules/Small/rules_s.ncs", "rules/Large/rules_s.ncs");

    [Theory]
    [InlineData("rules=Combat Tweaks / Full")]
    [InlineData("RULES = combat tweaks / full")]
    [InlineData("weapons:rules.ncs=rules/Combat Tweaks/Full")]
    public void Read_AChoiceAndOption_ByTheirNames_OrFileAndFolder(string argument)
    {
        var pick = Assert.Single(OptionArguments.Read([_weapons], [argument]).Value);

        Assert.Equal(new ModPick("weapons", "rules.ncs", "rules/Combat Tweaks/Full"), pick);
    }

    [Fact]
    public void Read_TwoModsWithAChoiceOfOneName_NeedTheModsId()
    {
        var unclear = OptionArguments.Read([_weapons, _shields], ["rules=Small"]);
        var clear = OptionArguments.Read([_weapons, _shields], ["shields:rules=Small"]);

        Assert.Contains("put the mod's id first", unclear.Error!.Recommendation, StringComparison.Ordinal);
        Assert.Equal("shields", Assert.Single(clear.Value).ModId);
    }

    [Theory]
    [InlineData("rules=Large", "The options for rules are: Combat Tweaks / Full, Vanilla.")]
    [InlineData("swords=Vanilla", "None of the mods named has a choice of that name. Its preview names each choice.")]
    [InlineData("Vanilla", "Write it as CHOICE=OPTION, or MOD_ID:CHOICE=OPTION.")]
    public void Read_SomethingThatNamesNoOption_SaysWhatWould(string argument, string recommendation)
    {
        var error = OptionArguments.Read([_weapons], [argument]).Error!;

        Assert.Equal(DiagnosticCodes.ModOptionUnknown, error.Code);
        Assert.Equal($"--option {argument} doesn't name an option.", error.Message);
        Assert.Equal(recommendation, error.Recommendation);
    }
}
