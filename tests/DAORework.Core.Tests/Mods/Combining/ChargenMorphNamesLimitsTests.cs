using DAORework.Core.Mods.Combining;
using Xunit;
using static DAORework.Core.Tests.Mods.Combining.ChargenMorphNamesTests;

namespace DAORework.Core.Tests.Mods.Combining;

/// <summary>
/// What keeps a mod's names safe to show (ADR-0069 §4): a cap on length and count, no invisible characters, a depth
/// past which a copy isn't read, and groups inside groups read together. The samples are made up here.
/// </summary>
public sealed class ChargenMorphNamesLimitsTests
{
    [Fact]
    public void Of_ALongName_IsCut_AndItsInvisibleCharactersDropped()
    {
        var name = "hf_‮har" + new string('a', 300);

        var shown = Assert.Single(Assert.Single(Assert.Single(ChargenMorphNames.Of(AddsOf(Hairs(Hair(name))))).Groups).Names);

        Assert.Equal(ChargenMorphNames.MaxLength, shown.Length);
        Assert.StartsWith("hf_har", shown, StringComparison.Ordinal);
        Assert.EndsWith("…", shown, StringComparison.Ordinal);
    }

    [Fact]
    public void Of_ManyNames_ShowsTheFirstOnes_AndSaysHowManyMore_UnderTheFullCount()
    {
        var hairs = Hairs(string.Concat(Enumerable.Range(1, ChargenMorphNames.MaxShown + 50).Select(i => Hair($"h_{i:000}"))));

        var kind = Assert.Single(ChargenMorphNames.Of(AddsOf(hairs)));
        var group = Assert.Single(kind.Groups);

        Assert.Equal($"{ChargenMorphNames.MaxShown + 50} hairstyles", kind.Heading);
        Assert.Equal(ChargenMorphNames.MaxShown, group.Names.Count);
        Assert.Equal(50, group.More);
        Assert.EndsWith($"h_{ChargenMorphNames.MaxShown}, and 50 more", group.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Read_ACopyFarDeeperThanTheGamesEverIs_CantBeRead()
    {
        static string Nested(int depth) =>
            Morph("<hairs>" + string.Concat(Enumerable.Repeat("<a>", depth)) + "<resource name=\"h\" />" + string.Concat(Enumerable.Repeat("</a>", depth)) + "</hairs>");

        Assert.NotNull(ChargenMorphEntries.Read(Nested(6)));
        Assert.Null(ChargenMorphEntries.Read(Nested(7)));
    }

    [Fact]
    public void Of_GroupsInsideGroups_AreReadTogether_NotAsTwoClaims()
    {
        var names = ChargenMorphNames.Of(AddsOf(Hairs("<human><female>" + Hair("x") + "</female></human>", inGroup: false)));

        Assert.Equal("Human, female", Assert.Single(Assert.Single(names).Groups).For);
    }

    [Fact]
    public void Same_IsTrueOnlyForTheSameNamesInTheSameGroups()
    {
        var once = ChargenMorphNames.Of(AddsOf(Hairs(Hair("a") + Hair("b"))));

        Assert.True(ChargenMorphNames.Same(once, ChargenMorphNames.Of(AddsOf(Hairs(Hair("a") + Hair("b"))))));
        Assert.False(ChargenMorphNames.Same(once, ChargenMorphNames.Of(AddsOf(Hairs(Hair("a") + Hair("c"))))));
        Assert.False(ChargenMorphNames.Same(once, []));
    }

    private static string Hair(string name) => $"<resource name=\"{name}\" cut=\"0\" />";

    private static string Hairs(string entries, bool inGroup = true) =>
        Morph(inGroup ? $"<hairs><human_female>{entries}</human_female></hairs>" : $"<hairs>{entries}</hairs>");
}
