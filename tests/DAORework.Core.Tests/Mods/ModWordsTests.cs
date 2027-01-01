using DAORework.Core.Mods.Library;
using Xunit;

namespace DAORework.Core.Tests.Mods;

/// <summary>The pictures and words a mod came with (P2.10-04, ADR-0049 §1, §3).</summary>
public sealed class ModWordsTests
{
    [Fact]
    public void Pictures_AreTheModsOwn_NeverItsTextures_NorAnAddInsGameFiles()
    {
        var addIn = Mod(ModKind.AddIn, "Manifest.xml", "preview.JPG", "shots/b.webp", "Contents/core/hair.dds", "Contents/core/menu.png", "readme.txt", "logo.tga");
        var overrideMod = Mod(ModKind.Override, "hair.dds", "screens/after.png", "screens/before.gif", "notes.bmp");

        Assert.Equal(["preview.JPG", "shots/b.webp"], ModWords.Pictures(addIn));
        Assert.Equal(["notes.bmp", "screens/after.png", "screens/before.gif"], ModWords.Pictures(overrideMod));
    }

    [Theory]
    [InlineData("Hair/hair 6/##0x5f4d60ae!0x1814cd01_txtr_1024x1024.png")]
    [InlineData("Hair/hair 6/##0x5f4d60ae!0x1814cd01_txtr_alpha_1024x1024.png")]
    [InlineData("hair_txtr.PNG")]
    [InlineData(@"dump\##0XABCDEF.jpg")]
    [InlineData("Hair/hf_har_ha6_0d.png")]
    [InlineData("robe_0N_l2.PNG")]
    [InlineData("robe_0sl3.jpg")]
    public void Pictures_OfATextureSavedAsAPicture_LeaveItOut(string texture)
    {
        Assert.False(ModWords.IsPicture(texture)); // #356: a texture sheet, found on a real hair mod.
        Assert.True(ModWords.IsPicture("shots/hair_txtr_compare.png")); // Only SimPE's suffix, not the word anywhere.
        Assert.True(ModWords.IsPicture("shots/robe_02.png"));
        Assert.Equal(["Hair/Screenshot20100106235951391.jpg", "pics/CarolHF.jpg"], ModWords.Pictures(Mod(ModKind.Override, texture, "pics/CarolHF.jpg", "Hair/Screenshot20100106235951391.jpg")));
    }

    [Fact]
    public void Readme_IsOneNamedLikeIt_ElseTheFirstText_OutsideAnAddInsContents()
    {
        Assert.Equal("ReadMe.md", ModWords.Readme(Mod(ModKind.AddIn, "Contents/a.txt", "ReadMe.md", "z.txt")));
        Assert.Equal("docs/Read_Me.txt", ModWords.Readme(Mod(ModKind.Override, "changelog.txt", "credits.txt", "docs/Read_Me.txt")));
        Assert.Equal("changelog.txt", ModWords.Readme(Mod(ModKind.Override, "changelog.txt", "notes.md")));
        Assert.Null(ModWords.Readme(Mod(ModKind.Override, "hair.dds")));
    }

    [Fact]
    public void FirstParagraph_SkipsWhatHasNoWords_AndKeepsPlainWords()
    {
        const string readme = "=====\r\n\r\nAdds **twelve** long hairstyles for [human](https://example.com) and elf women.\r\nWorks with any face.\r\n\r\nInstall: drop it in override.";

        Assert.Equal("Adds twelve long hairstyles for human and elf women. Works with any face.", ModWords.FirstParagraph(readme));
        Assert.Equal("More.", ModWords.FirstParagraph("# Long Hair\n## v1.2\n\nMore.")); // A title is the mod's name again.
    }

    [Theory]
    [InlineData("INSTALLATION:\nPlace all the textures into your override folder.\n\nUNINSTALLATION:\nRemove them.\n\nA red robe for the witch.", "A red robe for the witch.")]
    [InlineData("Install:\n--------\n\nExtract the files into\n\\packages\\core\\override\n\nNew eyes.", "New eyes.")]
    [InlineData("Drag and drop folders into the game's main folder.", null)]
    [InlineData("Installs a new quest in the camp.", "Installs a new quest in the camp.")]
    [InlineData("Removes the helmet from every portrait.", "Removes the helmet from every portrait.")]
    [InlineData("Place a chest anywhere you like.", "Place a chest anywhere you like.")]
    [InlineData("Install this mod to get longer hair for every elf.", "Install this mod to get longer hair for every elf.")]
    [InlineData("Install this mod to add it to your override folder.\n\nNew eyes.", "New eyes.")]
    [InlineData("Install with your mod manager.\n\nNew eyes.", "New eyes.")]
    [InlineData("To install this mod to get new eyes, run the file.\n\nNew eyes.", "New eyes.")]
    public void FirstParagraph_PassesOverInstallNotes(string readme, string? expected) =>
        Assert.Equal(expected, ModWords.FirstParagraph(readme));

    [Fact]
    public void FirstParagraph_IsCutAtAWord_AfterAboutFourHundredCharacters()
    {
        var paragraph = string.Join(' ', Enumerable.Repeat("hairstyle", 60));

        var cut = ModWords.FirstParagraph(paragraph)!;

        Assert.EndsWith("hairstyle…", cut, StringComparison.Ordinal);
        Assert.InRange(cut.Length, 300, ModWords.MaxDescription + 1);
    }

    [Fact]
    public void Plain_ReadsOnlyTheStartOfAHugeText_SoHostileMarkupStaysQuick()
    {
        var hostile = "Hello " + new string('[', 1_000_000); // Uncut, the link rules take seconds on this.

        Assert.InRange(ModWords.Plain(hostile)!.Length, 1, ModWords.MaxRead);
    }

    [Theory]
    [InlineData("<b>Bold</b> and [url=https://x]a link[/url]", "Bold and a link")]
    [InlineData("   ", null)]
    [InlineData("![shot](a.png) Nice", "Nice")]
    [InlineData("By Some_Modder: replaces hair_long_01.mmh [EN]", "By Some_Modder: replaces hair_long_01.mmh [EN]")]
    [InlineData("__Bold__ and *soft* and [img]https://x/a.png[/img]done", "Bold and soft and done")]
    public void Plain_KeepsNoMarkup(string text, string? expected)
    {
        Assert.Equal(expected, ModWords.Plain(text));
    }

    [Fact]
    public void AnAddInsManifest_GivesItsDescriptionAndPublisher_AsPlainText()
    {
        const string xml = """
            <AddInsList><AddInItem UID="dog_slot">
              <Title><LocalizedString DefaultText="Extra Dog Slot" /></Title>
              <Description DefaultText="Lets the &lt;b&gt;dog&lt;/b&gt; join  the party." />
              <Publisher><LocalizedString DefaultText="Mabari Fan" /></Publisher>
            </AddInItem></AddInsList>
            """;

        var manifest = AddInManifest.Parse(xml).Value;

        Assert.Equal("Extra Dog Slot", manifest.Name);
        Assert.Equal("Lets the dog join the party.", manifest.Description);
        Assert.Equal("Mabari Fan", manifest.Author);
    }

    [Fact]
    public void AnAddInsLongManifestDescription_IsCutAsAReadmesIs()
    {
        var xml = $"""<AddInItem UID="dog_slot"><Description DefaultText="{string.Join(' ', Enumerable.Repeat("woof", 300))}" /></AddInItem>""";

        var description = AddInManifest.Parse(xml).Value.Description!;

        Assert.InRange(description.Length, 300, ModWords.MaxDescription + 1);
    }

    private static LibraryMod Mod(ModKind kind, params string[] paths) =>
        new("m", "M", kind, [.. paths.Select(p => new LibraryModFile(p, 1, "sha"))]);
}
