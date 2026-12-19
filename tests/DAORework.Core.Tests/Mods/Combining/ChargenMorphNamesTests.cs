using DAORework.Core.Mods.Combining;
using Xunit;

namespace DAORework.Core.Tests.Mods.Combining;

/// <summary>Naming what a mod adds to character creation (P2.11-16, ADR-0069). The samples are made up here, not the game's file.</summary>
public sealed class ChargenMorphNamesTests
{
    private const string Game = """
        <morph_config>
          <hairs>
            <human_female><resource name="hf_har_base" cut="0" /></human_female>
            <elf_female><resource name="ef_har_base" cut="0" /></elf_female>
          </hairs>
          <heads><human_male><resource name="hm_hed_base" /></human_male></heads>
          <hair_colors><resource name="t3_har_base" /></hair_colors>
          <brow_stubble_colors><resource name="t3_brw_base" /></brow_stubble_colors>
        </morph_config>
        """;

    [Fact]
    public void Of_NamesOnlyWhatTheGamesCopyLacks_ByKind_InTheFilesOrder()
    {
        var mod = Morph("""
            <hairs>
              <human_female>
                <resource name="hf_har_base" cut="0" />
                <resource name="hf_har_long" cut="0" />
                <resource name="hf_har_braid" cut="0" />
              </human_female>
            </hairs>
            <heads><human_male><resource name="hm_hed_base" /><resource name="hm_hed_scar" /></human_male></heads>
            <hair_colors><resource name="t3_har_base" /><resource name="t3_har_red" /></hair_colors>
            """);

        var names = ChargenMorphNames.Of(AddsOf(mod));

        Assert.Equal(["2 hairstyles", "1 face", "1 colour"], names.Select(k => k.Heading));
        Assert.Equal([ChargenMorphKind.Hairstyle, ChargenMorphKind.Face, ChargenMorphKind.Colour], names.Select(k => k.Kind));
        var hair = Assert.Single(names[0].Groups);
        Assert.Equal("Human, female", hair.For);
        Assert.Equal(["hf_har_long", "hf_har_braid"], hair.Names);
        Assert.Equal("hf_har_long, hf_har_braid", hair.Text);
        var face = Assert.Single(names[1].Groups);
        Assert.Equal(("Human, male", "hm_hed_scar"), (face.For, Assert.Single(face.Names)));
        Assert.Equal("Hair", Assert.Single(names[2].Groups).For); // A colour says which list it's in.
    }

    [Fact]
    public void Of_TheSameHair_ForTwoRacesAndTwoCuts_IsNamedOnce_ForBoth()
    {
        var mod = Morph("""
            <hairs>
              <human_female><resource name="xx_har_long" cut="0" /><resource name="xx_har_long" cut="1" /></human_female>
              <elf_female><resource name="XX_HAR_LONG" cut="0" /></elf_female>
            </hairs>
            """);

        var names = ChargenMorphNames.Of(AddsOf(mod));

        var kind = Assert.Single(names);
        Assert.Equal("3 hairstyles", kind.Heading); // The row's count: each entry the game shows.
        var group = Assert.Single(kind.Groups);
        Assert.Equal("Human and elf, female", group.For);
        Assert.Equal(["xx_har_long"], group.Names);
    }

    [Theory]
    [InlineData("<dwarf_male><resource name=\"x\" /></dwarf_male><dwarf_female><resource name=\"x\" /></dwarf_female>", "Dwarf, male and female")]
    [InlineData("<female><resource name=\"x\" /></female>", "Female")]
    [InlineData("<qunari_male><resource name=\"x\" /></qunari_male><human_male><resource name=\"x\" /></human_male><elf_male><resource name=\"x\" /></elf_male>", "Human, elf and qunari, male")]
    [InlineData("<human_female><resource name=\"x\" /></human_female><dwarf_male><resource name=\"x\" /></dwarf_male>", "Human, female · Dwarf, male")]
    [InlineData("<human_female><resource name=\"x\" /></human_female><human_male><resource name=\"x\" /></human_male><elf_female><resource name=\"x\" /></elf_female>", "Human, male and female · Elf, female")]
    [InlineData("<human><resource name=\"x\" /></human><human_female><resource name=\"x\" /></human_female><male><resource name=\"x\" /></male>", "Human · Male")]
    [InlineData("<special_set><resource name=\"x\" /></special_set>", "special_set")]
    [InlineData("<resource name=\"x\" />", "Anyone")]
    public void Of_SaysWhoItsFor_FromTheGroupsAboveIt(string tattoos, string expected)
    {
        var names = ChargenMorphNames.Of(AddsOf(Morph($"<tattoos>{tattoos}</tattoos>")));

        Assert.Equal(expected, Assert.Single(Assert.Single(names).Groups).For);
    }

    [Fact]
    public void Of_GroupsNamesForTheSamePeople_AndKeepsOthersApart()
    {
        var mod = Morph("""
            <beards>
              <human_male><resource name="b_one" /><resource name="b_two" /></human_male>
              <dwarf_male><resource name="b_three" /></dwarf_male>
              <human_male><resource name="b_four" /></human_male>
            </beards>
            """);

        var groups = Assert.Single(ChargenMorphNames.Of(AddsOf(mod))).Groups;

        Assert.Equal(["Human, male", "Dwarf, male"], groups.Select(g => g.For));
        Assert.Equal(["b_one", "b_two", "b_four"], groups[0].Names);
    }

    [Fact]
    public void Of_ColoursOfTwoLists_WithTheSameName_AreNamedInEach()
    {
        var mod = Morph("""<skin_colours><resource name="c_warm" /></skin_colours><eye_color><resource name="c_warm" /></eye_color>""");

        var groups = Assert.Single(ChargenMorphNames.Of(AddsOf(mod))).Groups;

        Assert.Equal(["Skin", "Eye"], groups.Select(g => g.For));
    }

    [Fact]
    public void Of_AnEntryWithoutAName_IsUnnamed_AndSeveralSayHowMany()
    {
        var one = ChargenMorphNames.Of(AddsOf(Morph("""<skins><human_male><resource tint="3" /></human_male></skins>""")));
        var two = ChargenMorphNames.Of(AddsOf(Morph("""<skins><human_male><resource tint="3" /><resource name="  " /></human_male></skins>""")));

        Assert.Equal(["Unnamed"], Assert.Single(Assert.Single(one).Groups).Names); // The word the player reads.
        Assert.Equal(["Unnamed (2)"], Assert.Single(Assert.Single(two).Groups).Names);
    }

    [Fact]
    public void Of_LeavesOutWhatHasNoWord_ThoughItIsCounted()
    {
        var mod = Morph("""<brow_stubble_colors><resource name="t3_brw_new" /></brow_stubble_colors><mystery><resource name="m" /></mystery>""");

        var adds = AddsOf(mod);

        Assert.Equal(2, adds!.Entries.Count);
        Assert.Empty(ChargenMorphNames.Of(adds));
    }

    [Fact]
    public void Of_WhatWasntCounted_IsNeverNamed_ThoughItHoldsEntries()
    {
        var entries = new[] { new ChargenMorphEntry(ChargenMorphKind.Hairstyle, "hairs", ["human_male"], "h") };
        var uncounted = new ChargenMorphAdds(new Dictionary<ChargenMorphKind, int> { [ChargenMorphKind.Hairstyle] = 1 }, Counted: false) { Entries = entries };

        Assert.Empty(ChargenMorphNames.Of(uncounted));
        Assert.Single(ChargenMorphNames.Of(uncounted with { Counted = true }));
    }

    [Fact]
    public void Of_AModThatCantBeCounted_NamesNothing()
    {
        var one = ChargenMorphEntries.Read(Morph("""<hairs><human_male><resource name="h" /></human_male></hairs>"""))!; // Read never fails on this well-formed sample.
        var alone = new ChargenMorphTally(new Dictionary<string, ChargenMorphEntries> { ["mod"] = one }, game: null);

        Assert.Same(ChargenMorphAdds.Uncounted, alone.AddsOf("mod"));
        Assert.Empty(ChargenMorphNames.Of(alone.AddsOf("mod")));
        Assert.Empty(ChargenMorphNames.Of(null));
    }

    internal static ChargenMorphAdds? AddsOf(string mod)
    {
        var copies = new Dictionary<string, ChargenMorphEntries> { ["mod"] = ChargenMorphEntries.Read(mod)! }; // Every sample here is well-formed.
        return new ChargenMorphTally(copies, ChargenMorphEntries.Read(Game)).AddsOf("mod");
    }

    internal static string Morph(string sections) => $"<morph_config>{sections}</morph_config>";
}
