using DAORework.Core.Catalog;
using DAORework.Core.Mods.Library;
using DAORework.Core.Tests.Catalog;
using Xunit;

namespace DAORework.Core.Tests.Mods.Programs;

/// <summary>P2.8-10 (ADR-0033 §1a, §1b and §5a): plugins go where DAO Lib loads them. File lists only, as Nexus publishes them.</summary>
public sealed class DaoLibPluginTests
{
    private const string Plugins = "bin_ship/daolib/plugins/";

    private static readonly KnownItemsCatalog _catalog = KnownItemsCatalogTests.CatalogOf(
        [KnownItemsCatalogTests.Item(DaoLibPlugins.CatalogId) with { Fingerprints = [new KnownItemFingerprint(FingerprintKind.GameFile, "bin_ship/daolib/addresses/daoaddresses-code.index")] }],
        []);

    [Theory]
    [InlineData("nologin/nologin.dll", "nologin/nologin.dll")]
    [InlineData("NoLogin/nologin.DLL", "NoLogin/nologin.DLL")]
    [InlineData("interfaceupscaler/interfaceupscaler.dll|interfaceupscaler/interfaceupscaler.ini", "interfaceupscaler/interfaceupscaler.dll|interfaceupscaler/interfaceupscaler.ini")]
    [InlineData("pickerslots/pickerslots.dll|partyhud/partyhud.dll", "pickerslots/pickerslots.dll|partyhud/partyhud.dll")]
    [InlineData("plugins/debuglog/debuglog.dll", "debuglog/debuglog.dll")]
    [InlineData("daolib/plugins/debuglog/debuglog.dll", "debuglog/debuglog.dll")]
    [InlineData("Party 1.2/plugins/partyhud/partyhud.dll", "partyhud/partyhud.dll")]
    [InlineData("Party 1.2/partyhud/partyhud.dll|Party 1.2/readme.txt", "partyhud/partyhud.dll")]
    [InlineData("nologin/nologin.dll|readme.txt|__MACOSX/nologin/._nologin.dll", "nologin/nologin.dll")]
    [InlineData("turns/turns.dll|turns/override/rules.gda|turns/helper/helper.dll", "turns/turns.dll|turns/override/rules.gda|turns/helper/helper.dll")]
    public void PluginFolders_GoAmongDaoLibsPlugins(string files, string expected)
    {
        Assert.Equal(ArchiveShape.GameProgram, Shape(files));
        Assert.Equal(expected.Split('|').Select(f => Plugins + f), Targets(files));
    }

    [Theory]
    [InlineData("bin_ship/daolib/plugins/turnbased/turnbased.dll|bin_ship/daolib/plugins/turnbased/override/rules.gda")]
    [InlineData("bin_ship/dinput8.dll|bin_ship/daolib/addresses/daoaddresses-code.index")]
    public void ABinShipFolder_WithItsOwnGameData_GoesInAsPacked(string files)
    {
        Assert.Equal(ArchiveShape.GameProgram, Shape(files));
        Assert.Equal(files.Split('|'), Targets(files));
    }

    [Theory]
    [InlineData("d3d9.dll|dxgi.dll|Luma/Luma.dll|Luma/shader.fx", "d3d9.dll|dxgi.dll|Luma/Luma.dll|Luma/shader.fx")]
    [InlineData("Luma 0.6.9/d3d9.dll|Luma 0.6.9/Luma/shader.fx", "d3d9.dll|Luma/shader.fx")]
    [InlineData("Luma/Luma.dll|Luma/d3d9.dll", "Luma.dll|d3d9.dll")]
    [InlineData("dinput8/dinput8.dll", "dinput8.dll")]
    public void DllsForBinShipItself_GoThereAsBefore(string files, string expected)
    {
        Assert.Equal(ArchiveShape.GameProgram, Shape(files));
        Assert.Equal(expected.Split('|').Select(f => "bin_ship/" + f), Targets(files));
    }

    [Theory]
    [InlineData("nologin/nologin.dll|override/table.gda")]
    [InlineData("bin_ship/daolib/plugins/x/x.dll|packages/core/override/table.gda")]
    [InlineData("bin_ship/daolib/plugins/x/override/table.gda")]
    [InlineData("Option A/x/x.dll|Option B/x/x.dll")]
    [InlineData("a/b/c/x/x.dll")]
    [InlineData("x/x.dll|tools/helper.dll")]
    [InlineData("x/x.dll|fix.asi")]
    public void PartsForElsewhere_OrMoreThanOneCopy_StaysAnOverrideMod(string files)
    {
        Assert.Equal(ArchiveShape.Override, Shape(files));
    }

    [Theory]
    [InlineData("nologin/nologin.dll", ModKind.GameProgram, true)]
    [InlineData("bin_ship/daolib/plugins/x/x.dll", ModKind.GameProgram, true)]
    [InlineData("bin_ship/daolib/plugins/x/x.dll|bin_ship/daolib/addresses/daoaddresses-code.index", ModKind.GameProgram, false)]
    [InlineData("d3d9.dll", ModKind.GameProgram, false)]
    [InlineData("nologin/nologin.dll", ModKind.Override, false)]
    public void NeedsDaoLib_OnlyForAPluginThatDoesNotBringIt(string files, ModKind kind, bool needed)
    {
        Assert.Equal(needed, DaoLibPlugins.NeedsDaoLib(new LibraryMod("id", "Mod", kind, Files(files)), _catalog));
    }

    private static ArchiveShape Shape(string files) => ArchiveClassifier.Classify(files.Split('|')).Value.Shape;

    private static IEnumerable<string> Targets(string files) => GameProgramLayout.Targets(Files(files)).Select(t => t.TargetPath);

    private static List<LibraryModFile> Files(string files) => [.. files.Split('|').Select(p => new LibraryModFile(p, 1, "h"))];
}
