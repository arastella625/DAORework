using DAORework.Core.Mods.Library;
using Xunit;

namespace DAORework.Core.Tests.Mods;

/// <summary>Options inside a mod (ADR-0053), on made-up mods laid out as real option mods are.</summary>
public sealed class ModOptionsTests
{
    [Fact]
    public void Find_VersionsInSideBySideFolders_AreOneChoice_NamedByTheirFolders()
    {
        var mod = Mods.Override("robe", "robe/Purple/robe_0d.dds", "robe/Purple/robe_0n.dds", "robe/White/robe_0d.dds", "robe/White/robe_0n.dds");

        var choice = Assert.Single(ModOptions.Find(mod));

        Assert.Equal("robe", choice.Name);
        Assert.Equal(["Purple", "White"], choice.Options.Select(o => o.Name));
        Assert.Equal(["robe_0d.dds", "robe_0n.dds"], choice.FileNames);
    }

    [Fact]
    public void Find_TwoSetsOfVersions_AreTwoChoices_AndDeeperFoldersAreNamedWhole()
    {
        var mod = Mods.Override(
            "weapons",
            "rules/Vanilla/rules.ncs",
            "rules/Tweaks - Learned/Full/rules.ncs",
            "rules/Tweaks - Learned/Standard/rules.ncs",
            "talent/Vanilla/talent.ncs",
            "talent/Tweaks/talent.ncs");

        var choices = ModOptions.Find(mod);

        Assert.Equal(["rules", "talent"], choices.Select(c => c.Name));
        Assert.Equal(["Vanilla", "Tweaks - Learned / Full", "Tweaks - Learned / Standard"], choices[0].Options.Select(o => o.Name));
        Assert.Equal(2, choices[1].Options.Count);
    }

    [Fact]
    public void Find_ABaseFileAndColours_PicksOnlyTheCopies_AndTheBaseIsAnOption()
    {
        var mod = Mods.Override(
            "headdress",
            "Headdress/Hair/Ballet/ballet.mmh",
            "Headdress/Hair/Ballet/ballet.dds",
            "Headdress/Colours/Blue/ballet.dds",
            "Headdress/Colours/Red/ballet.dds");

        var choice = Assert.Single(ModOptions.Find(mod));

        Assert.Equal(["Hair / Ballet", "Colours / Blue", "Colours / Red"], choice.Options.Select(o => o.Name));
        Assert.Equal(["ballet.dds"], choice.FileNames);
    }

    [Fact]
    public void Find_ACopyInTheSharedFolderItself_IsAsItComes()
    {
        var mod = Mods.Override("eyes", "textures/eyes.erf", "textures/medium/eyes.erf");

        var choice = Assert.Single(ModOptions.Find(mod));

        Assert.Equal([ModOptions.AsItComes, "medium"], choice.Options.Select(o => o.Name));
    }

    [Fact]
    public void Find_NoSharedFolder_OrTwoChoicesOfOneName_AreNamedByTheirFile()
    {
        var top = Mods.Override("top", "hair.dds", "Blue/hair.dds");
        var twice = Mods.Override("twice", "Pack/A/one.dds", "Pack/Colours/B/one.dds", "Pack/C/two.dds", "Pack/Colours/D/two.dds");

        Assert.Equal("hair.dds", Assert.Single(ModOptions.Find(top)).Name);
        Assert.Equal(["one.dds", "two.dds"], ModOptions.Find(twice).Select(c => c.Name));
    }

    [Fact]
    public void Find_SameContent_ReadmesAndAddIns_AreNoChoice()
    {
        var same = Mods.Override("same", "A/hair.dds#h1", "B/hair.dds#h1");
        var readmes = Mods.Override("fixes", "Alistair/README.txt", "Cullen/README.txt", "Alistair/a.ncs", "Cullen/c.ncs");
        var addIn = Mods.AddIn("dog", "Extra_Dog_Slot", "Manifest.xml", "Contents/addins/Extra_Dog_Slot/Manifest.xml");

        Assert.Empty(ModOptions.Find(same));
        Assert.Empty(ModOptions.Find(readmes));
        Assert.Empty(ModOptions.Find(addIn));
    }

    [Theory]
    [InlineData("chargenmorphcfg.xml")] // Every copy is combined (ADR-0025), so none is picked.
    [InlineData("preview.jpg")]
    [InlineData("._hair.dds")]
    [InlineData("setup.exe")]
    public void Find_FilesTheGameDoesNotPickBetween_AreNoChoice(string name)
    {
        var mod = Mods.Override("pack", $"Long/{name}", $"Short/{name}", "Long/long.dds", "Short/short.dds");

        Assert.Empty(ModOptions.Find(mod));
    }

    [Fact]
    public void Note_SaysEachChoice_AndWhatTheGameGetsForNow()
    {
        var one = ModOptions.Find(Mods.Override("robe", "robe/Purple/robe.dds", "robe/White/robe.dds"));
        var two = ModOptions.Find(Mods.Override("weapons", "rules/A/rules.ncs", "rules/B/rules.ncs", "rules/C/rules.ncs", "talent/A/talent.ncs", "talent/B/talent.ncs"));

        Assert.Null(ModOptions.Note([]));
        Assert.Equal("It comes with 2 options. For now it gives the game the last of them, in its own order.", ModOptions.Note(one));
        Assert.Equal("It comes with options: rules has 3 and talent has 2. For now it gives the game the last of each, in its own order.", ModOptions.Note(two));
    }
}
