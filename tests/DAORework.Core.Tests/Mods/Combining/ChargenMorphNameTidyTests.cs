using DAORework.Core.Mods.Combining;
using Xunit;
using static DAORework.Core.Tests.Mods.Combining.ChargenMorphNamesTests;

namespace DAORework.Core.Tests.Mods.Combining;

/// <summary>Names tidied by a fixed rule, and kept as written on request (ADR-0069 §2, the owner, 2026-12-19). Made up here.</summary>
public sealed class ChargenMorphNameTidyTests
{
    [Theory]
    [InlineData("hf_har_braid_long", "Braid long")]
    [InlineData("HM_HED_scar", "Scar")]
    [InlineData("ef_brd__short___one", "Short one")]
    [InlineData("hf_har_ha12.mmh", "Ha12")]
    [InlineData("df_tat_Blood Line", "Blood Line")]
    [InlineData("long_hf_har", "Long hf har")]
    [InlineData("t3_har_copper", "T3 har copper")]
    [InlineData("hf_har", "hf_har")]
    [InlineData("_", "_")]
    [InlineData("hf_har.mmh", "hf_har.mmh")]
    [InlineData("eye_of_storm", "Eye of storm")]
    [InlineData("har_eye_green", "Eye green")]
    [InlineData("hf_eye_blue", "Blue")]
    [InlineData("qm_skn_eye_grey", "Grey")]
    [InlineData("Mhair1_0", "Mhair1")]
    [InlineData("hf_har_long_0.mmh", "Long")]
    [InlineData("hf_har_ha10", "Ha10")]
    [InlineData("hf_har_long_10", "Long 10")]
    [InlineData("hf_har_long_00", "Long 00")]
    [InlineData("hf_har_0_long", "0 long")]
    [InlineData("hf_har_long_0_0", "Long 0")]
    [InlineData("hf_har_0", "0")]
    public void Of_DropsTheEndingTheCodesAtTheStartAndALoneZeroAtTheEnd_AndNothingElse(string name, string expected)
    {
        Assert.Equal(expected, ChargenMorphNameTidy.Of(name));
    }

    [Fact]
    public void Of_Groups_GiveBothTheTidiedNamesAndTheNamesAsWritten_InTheSameOrder()
    {
        var group = Group(Hair("hf_har_braid_long") + Hair("hf_har_crown"));

        Assert.Equal(["hf_har_braid_long", "hf_har_crown"], group.Names);
        Assert.Equal(["Braid long", "Crown"], group.Tidied);
        Assert.Equal("Braid long, Crown", group.TidiedText);
        Assert.Equal("hf_har_braid_long, hf_har_crown", group.Text);
    }

    [Fact]
    public void Of_TwoNamesThatTidyAlike_AreShownAsWritten_SoNeitherHides()
    {
        var group = Group(Hair("hf_har_long") + Hair("hf_hed_LONG") + Hair("hf_har_short"));

        Assert.Equal(["hf_har_long", "hf_hed_LONG", "Short"], group.Tidied);
    }

    [Fact]
    public void Of_TwoNamesAlikeButForALoneZero_AreShownAsWritten()
    {
        var group = Group(Hair("hf_har_long") + Hair("hf_har_long_0") + Hair("hf_har_short_0"));

        Assert.Equal(["hf_har_long", "hf_har_long_0", "Short"], group.Tidied);
    }

    [Fact]
    public void Of_ATidiedName_LosesItsInvisibleCharacters_AndIsCut()
    {
        var group = Group(Hair("hf‮_har_" + new string('a', 300)) + Hair("‏hf_har_‭crown"));

        Assert.Equal(ChargenMorphNames.MaxLength, group.Tidied[0].Length);
        Assert.StartsWith("Aaa", group.Tidied[0], StringComparison.Ordinal);
        Assert.EndsWith("…", group.Tidied[0], StringComparison.Ordinal);
        Assert.Equal("Crown", group.Tidied[1]);
    }

    [Fact]
    public void Of_UnnamedEntries_ReadTheSameEitherWay()
    {
        var group = Group("<resource cut=\"0\" /><resource cut=\"1\" />");

        Assert.Equal(["Unnamed (2)"], group.Tidied);
        Assert.Equal(group.Names, group.Tidied);
    }

    [Fact]
    public void Of_PastTheFirstOnesShown_BothSayHowManyMore()
    {
        var group = Group(string.Concat(Enumerable.Range(1, ChargenMorphNames.MaxShown + 3).Select(i => Hair($"hf_har_h{i:000}"))));

        Assert.Equal(ChargenMorphNames.MaxShown, group.Tidied.Count);
        Assert.EndsWith($"H{ChargenMorphNames.MaxShown}, and 3 more", group.TidiedText, StringComparison.Ordinal);
    }

    [Fact]
    public void AGroupGivenNoTidiedNames_TidiesToTheNamesAsWritten()
    {
        var group = new ChargenMorphNameGroup("Anyone", ["a_b"]);

        Assert.Same(group.Names, group.Tidied);
    }

    [Fact]
    public void WhyNone_SaysWhy_OnlyForAModThatCouldntBeCounted()
    {
        Assert.Equal(
            "DAORework can't name what it adds: it couldn't read your game's own list to see what's new.",
            ChargenMorphNames.WhyNone(ChargenMorphAdds.Uncounted)); // The words the player reads.
        Assert.Null(ChargenMorphNames.WhyNone(AddsOf(Morph("<hairs><human_female>" + Hair("hf_har_x") + "</human_female></hairs>"))));
        Assert.Null(ChargenMorphNames.WhyNone(null));
    }

    private static ChargenMorphNameGroup Group(string hairs) =>
        Assert.Single(Assert.Single(ChargenMorphNames.Of(AddsOf(Morph($"<hairs><human_female>{hairs}</human_female></hairs>")))).Groups);

    private static string Hair(string name) => $"<resource name=\"{name}\" cut=\"0\" />";
}
