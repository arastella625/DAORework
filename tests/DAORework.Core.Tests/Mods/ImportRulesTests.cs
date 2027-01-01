using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;
using Xunit;

namespace DAORework.Core.Tests.Mods;

/// <summary>The pure rules behind importing a download (P2-07).</summary>
public sealed class ImportRulesTests
{
    [Theory]
    [InlineData("textures/hair.dds", true)]
    [InlineData("Manifest.xml", true)]
    [InlineData("../evil.txt", false)]
    [InlineData("a/../../evil.txt", false)]
    [InlineData("/etc/passwd", false)]
    [InlineData(@"C:\Windows\evil.dll", false)]
    [InlineData(@"a\b.dds", false)]
    [InlineData("a//b.dds", false)]
    [InlineData("./a.dds", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void ModPath_IsSafe_OnlyForPathsThatStayInsideTheMod(string? path, bool safe)
    {
        Assert.Equal(safe, ModPath.IsSafe(path));
    }

    [Theory]
    [InlineData("textures/hair.dds", true)]
    [InlineData("console.txt", true)]
    [InlineData("com10.dds", true)]
    [InlineData("v1.2/hair.dds", true)]
    [InlineData("SCREEN~1.PNG", true)] // A short name only clashes where short names are on; writing never overwrites.
    [InlineData("sub./shot.png", false)]
    [InlineData("readme.txt.", false)]
    [InlineData("readme.txt ", false)]
    [InlineData("textures /hair.dds", false)]
    [InlineData("...", false)]
    [InlineData("NUL", false)]
    [InlineData("nul.txt", false)]
    [InlineData("NUL.tar.gz", false)]
    [InlineData("CON ", false)]
    [InlineData("textures/COM1.png", false)]
    [InlineData("COM¹", false)]
    [InlineData("lpt9 .dds", false)]
    [InlineData("CONOUT$", false)]
    public void WindowsFileNames_AreKept_OnlyWhenWindowsWouldNotChangeThem(string path, bool kept)
    {
        Assert.Equal(kept, WindowsFileNames.AreKept(path));
    }

    [Fact]
    public void Classify_ADownloadWithANameWindowsWouldChange_IsRefused_WithWhatToDo()
    {
        var result = ArchiveClassifier.Classify(["sub/a.dds", "sub./a.dds"]);

        Assert.Equal(DiagnosticCodes.ModImportInvalid, result.Error!.Code);
        Assert.Contains("'sub./a.dds' has a name Windows would change. Ask the mod's author", result.Error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Classify_AWrappedDazip_ChecksOnlyTheDazipsName_SinceNothingElseIsWrittenAsTheMod()
    {
        var result = ArchiveClassifier.Classify(["Better Hair.dazip", "Source files /hair.psd", "Old/aux.txt"]);

        Assert.Equal(new ArchiveClassification(ArchiveShape.WrappedAddIn, "Better Hair.dazip"), result.Value);
        Assert.True(ArchiveClassifier.Classify(["NUL.dazip"]).IsFailure);
    }

    [Fact]
    public void AddInManifest_TakesTheUidAndTheLocalizedTitle()
    {
        const string xml = "<Manifest><AddInsList><AddInItem UID=\"Extra_Dog_Slot\" Name=\"EDS\"><Title><LocalizedString DefaultText=\"Extra Dog Slot\" /></Title></AddInItem></AddInsList></Manifest>";

        Assert.Equal(new AddInManifest("Extra_Dog_Slot", "Extra Dog Slot"), AddInManifest.Parse(xml).Value);
    }

    [Theory]
    [InlineData("<Manifest><AddInsList><AddInItem UID=\"u\" Name=\"QwinnFixpack3\" /></AddInsList></Manifest>", "QwinnFixpack3")]
    [InlineData("<Manifest><AddInsList><AddInItem UID=\"only_uid\" /></AddInsList></Manifest>", "only_uid")]
    [InlineData("<Manifest><AddInsList><AddInItem UID=\"u\"><Title DefaultText=\"From Title\" /></AddInItem></AddInsList></Manifest>", "From Title")]
    public void AddInManifest_NameFallsBackFromTitleToNameToUid(string xml, string name)
    {
        Assert.Equal(name, AddInManifest.Parse(xml).Value.Name);
    }

    [Theory]
    [InlineData("<Manifest><AddInsList /></Manifest>", "no AddInItem with a UID")]
    [InlineData("<Manifest><AddInsList><AddInItem Name=\"x\" /></AddInsList></Manifest>", "no AddInItem with a UID")]
    [InlineData("<Manifest", "not valid XML")]
    public void AddInManifest_Unusable_Fails(string xml, string message)
    {
        var error = AddInManifest.Parse(xml).Error!;

        Assert.Equal(DiagnosticCodes.ModImportInvalid, error.Code);
        Assert.Contains(message, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddInManifest_WithADtd_IsRefused_WithoutExpandingItsEntities()
    {
        // Nested entities grow tenfold at each level, as a "billion laughs" file does with more of them (#279).
        const string xml = "<?xml version=\"1.0\"?><!DOCTYPE Manifest [<!ENTITY a \"aaaaaaaaaa\"><!ENTITY b \"&a;&a;&a;&a;&a;&a;&a;&a;&a;&a;\">]>"
            + "<Manifest><AddInsList><AddInItem UID=\"&b;\" /></AddInsList></Manifest>";

        Assert.False(AddInManifest.Parse(xml).TryGetValue(out var read, out var error), $"The manifest was read, with the UID {read?.Uid}.");
        Assert.Equal(DiagnosticCodes.ModImportInvalid, error.Code);
        Assert.Equal("This is not a usable .dazip: its Manifest.xml has a DOCTYPE, which add-ins made with the game's toolset never have.", error.Message);
    }

    [Fact]
    public void Classify_ManifestAndContents_IsAnAddIn()
    {
        Assert.Equal(new ArchiveClassification(ArchiveShape.AddIn), ArchiveClassifier.Classify(["manifest.xml", "Contents/addins/u/x.gda"]).Value);
    }

    [Fact]
    public void Classify_OneDazipInside_IsAWrappedAddIn()
    {
        Assert.Equal(new ArchiveClassification(ArchiveShape.WrappedAddIn, "QUDAO Fixpack v3_5.dazip"), ArchiveClassifier.Classify(["QUDAO Fixpack v3_5.dazip", "readme.txt"]).Value);
    }

    [Theory]
    [InlineData("bin_ship/dinput8.dll", "bin_ship/daolib/addresses/1.05.txt", "readme.txt")]
    [InlineData("BIN_SHIP/dinput8.dll")]
    [InlineData("DAO Lib 1.2/bin_ship/dinput8.dll", "DAO Lib 1.2/readme.txt")]
    [InlineData("d3d9.dll", "dxgi.dll", "ReShade.ini", "Luma/shader.fx")]
    [InlineData("Luma 0.6.9/d3d9.dll", "Luma 0.6.9/Luma/shader.fx")]
    public void Classify_ForBinShip_InEitherShape_IsAGameProgram(params string[] files)
    {
        Assert.Equal(ArchiveShape.GameProgram, ArchiveClassifier.Classify(files).Value.Shape);
    }

    [Theory]
    [InlineData("hair.dds", "tool.dll")]
    [InlineData("bin_ship/dinput8.dll", "override/table.gda")]
    [InlineData("Mod/Tools/helper.dll", "Mod/readme.txt")]
    [InlineData("a/x.dll", "b/y.dll")]
    [InlineData("readme.txt")]
    public void Classify_GameDataOrNoProgramAtTheRoot_StaysAnOverrideMod(params string[] files)
    {
        Assert.Equal(ArchiveShape.Override, ArchiveClassifier.Classify(files).Value.Shape);
    }

    [Fact]
    public void Classify_LooseFiles_IsAnOverrideMod()
    {
        Assert.Equal(ArchiveShape.Override, ArchiveClassifier.Classify(["Better Hair/hair.dds", "Manifest.xml"]).Value.Shape);
    }

    [Theory]
    [InlineData(new string[0], "the archive is empty")]
    [InlineData(new[] { "a.dazip", "b.dazip" }, "holds 2 .dazip files")]
    [InlineData(new[] { "ok.dds", "../../evil.txt" }, "'../../evil.txt' would be written outside")]
    public void Classify_Unusable_Fails(string[] files, string message)
    {
        var error = ArchiveClassifier.Classify(files).Error!;

        Assert.Equal(DiagnosticCodes.ModImportInvalid, error.Code);
        Assert.Contains(message, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Qwinn's Ultimate DAO Fixpack", "6A2788E24D900BEA", "qwinn-s-ultimate-dao-fixpack-6a2788e2")]
    [InlineData("Extra Dog Slot", "973f9879f5301581", "extra-dog-slot-973f9879")]
    [InlineData("!!!", "0123456789", "mod-01234567")]
    [InlineData("A very long mod name that goes on and on for far too long", "abcdef0123", "a-very-long-mod-name-that-goes-on-and-on-abcdef01")]
    public void ModIds_Create_IsASlugAndAHashPrefix(string name, string sha, string id)
    {
        Assert.Equal(id, ModIds.Create(name, sha));
    }

    [Theory]
    [InlineData("Better Hair-1234-1-0-1600000000", "Better Hair")]
    [InlineData("QUDAO Fixpack v3.5-4689-3-5-1550475932", "QUDAO Fixpack v3.5")]
    [InlineData("Loose Mod", "Loose Mod")]
    [InlineData("1234", "1234")]
    public void ModIds_NameFromFileName_DropsTheNexusSuffix(string stem, string name)
    {
        Assert.Equal(name, ModIds.NameFromFileName(stem));
    }

    [Theory]
    [InlineData("DAOLib 0.11.0 7052 0.11.0 2026-11-10T23-35Z h5CLGYWD", "DAOLib 0.11.0")]
    [InlineData("DAOLib 0.12.0 7052 0.12.0 2026-11-13T22-11Z CcZDlyQF", "DAOLib 0.12.0")]
    [InlineData("Dragon Age - Native Controller Framework v2.2.1b 7051 2.2.1b 2026-11-10T20-45Z ZJU7TXc5", "Dragon Age - Native Controller Framework v2.2.1b")]
    [InlineData("Better Hair 1234 1.0 beta 2 2026-11-10T23-35Z h5CLGYWD", "Better Hair")] // A version with spaces.
    [InlineData("Better Hair 1234 2026-11-10T23-35Z h5CLGYWD", "Better Hair")] // No version.
    [InlineData("Better Hair 1234 2 2026-11-10T23-35Z h5CLGYWD", "Better Hair")]
    [InlineData("Better Hair 1234 1.0 2026-11-10T23-35Z h5CLGYWD (1)", "Better Hair")]
    [InlineData("Better Hair 1234 1.0 2026-11-10T23-35Z h5CLGYWD(2)", "Better Hair")]
    [InlineData("Dragon Age 2 Hair 1234 1.0 2026-11-10T23-35Z h5CLGYWD", "Dragon Age 2 Hair")]
    [InlineData("Armor 2048 1234 1.0 2026-11-10T23-35Z h5CLGYWD", "Armor 2048")]
    [InlineData("300 1234 1.0 2026-11-10T23-35Z h5CLGYWD", "300")]
    [InlineData("300 45 1.0 2026-11-10T23-35Z h5CLGYWD", "300")]
    [InlineData("Better Hair 45 1.0 2026-11-10T23-35Z h5CLGYWD", "Better Hair")] // An old mod's page.
    [InlineData("Better Hair-2 1234 1.0 2026-11-10T23-35Z h5CLGYWD", "Better Hair-2")] // Only one suffix goes.
    public void ModIds_NameFromFileName_DropsWhatNexusAddsSince2026(string stem, string name)
    {
        Assert.Equal(name, ModIds.NameFromFileName(stem));
    }

    [Theory]
    [InlineData("Better Hair 1.0 2026-11-10T23-35Z h5CLGYWD")] // No page number.
    [InlineData("1234 1.0 2026-11-10T23-35Z h5CLGYWD")] // No name.
    [InlineData("Better Hair 1234 1.0 2026-11-10T23-35Z")] // No file id.
    [InlineData("Screenshots 2026")]
    [InlineData("Loose Mod (1)")]
    public void ModIds_NameFromFileName_KeepsANameNexusDidNotEnd(string stem)
    {
        Assert.Equal(stem, ModIds.NameFromFileName(stem));
    }

    [Theory]
    [InlineData("Better Hair-1234-1-0-1600000000", "Better Hair")]
    [InlineData("DAOLib 0.11.0 7052 0.11.0 2026-11-10T23-35Z h5CLGYWD", "DAOLib 0.11.0 7052 0.11.0 2026-11-10T23-35Z h5CLGYWD")]
    public void ModIds_IdNameFromFileName_NeverChanges_SoADownloadKeepsItsId(string stem, string name)
    {
        Assert.Equal(name, ModIds.IdNameFromFileName(stem));
    }
}
