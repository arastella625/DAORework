using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Saves;
using Xunit;

namespace DAORework.Core.Tests.Saves;

/// <summary>One entry that could write anywhere but its own place in the saves folder refuses the whole backup (ADR-0068 §1).</summary>
public sealed class SaveBackupEntryRulesTests
{
    private const string Good = "Characters/Lyra/Saves/Slot_1/Slot_1.das";

    [Fact]
    public void Check_AnOrdinaryBackup_GivesEachFileItsPlaceUnderCharacters()
    {
        var entries = Check(SaveBackupEntryRules.ManifestName, Good, "Characters/Lyra/Saves/Slot_1/screen.dds").Value;

        Assert.Equal(["Lyra/Saves/Slot_1/Slot_1.das", "Lyra/Saves/Slot_1/screen.dds"], entries.Select(e => e.Path));
    }

    [Fact]
    public void Check_ABackupOfNoSaves_IsFine()
    {
        Assert.Empty(Check(SaveBackupEntryRules.ManifestName).Value);
    }

    [Theory]
    [InlineData("Characters/../evil.das")]
    [InlineData("Characters/Lyra/../../evil.das")]
    [InlineData("../Characters/evil.das")]
    [InlineData("/Characters/evil.das")]
    [InlineData("C:/Characters/evil.das")]
    [InlineData(@"Characters\Lyra\evil.das")]
    [InlineData(@"Characters/Lyra\..\..\evil.das")]
    [InlineData("Characters/x.das:hidden")]
    [InlineData("Characters/Lyra/")]
    [InlineData("Characters/")]
    [InlineData("Characters//x.das")]
    [InlineData("Characters/Lyra./x.das")]
    [InlineData("Characters/Lyra /x.das")]
    [InlineData("Characters/NUL")]
    [InlineData("Characters/Lyra/con.das")]
    [InlineData("Characters/what?.das")]
    [InlineData("Characters/tab\t.das")]
    [InlineData("characters/Lyra/x.das")]
    [InlineData("Settings/AddIns.xml")]
    [InlineData("readme.txt")]
    [InlineData("Manifest.json")]
    [InlineData("Characters/Lyra/x.das" + SaveBackupEntryRules.UnfinishedSuffix)]
    public void Check_AnEntryThatIsntAPlainFileUnderCharacters_RefusesTheWholeBackup(string entry)
    {
        AssertRefused(Check(SaveBackupEntryRules.ManifestName, Good, entry));
    }

    [Theory]
    [InlineData("Characters/Lyra/helper.exe")]
    [InlineData("Characters/Lyra/helper.DLL")]
    [InlineData("Characters/Lyra/Saves/Slot_1/play.lnk")]
    public void Check_AProgram_RefusesTheWholeBackup_AndNamesIt(string entry)
    {
        var refused = Check(SaveBackupEntryRules.ManifestName, Good, entry);

        AssertRefused(refused);
        Assert.Contains(entry["Characters/".Length..], refused.Error!.Message, StringComparison.Ordinal); // A failure has an error.
    }

    [Theory]
    [InlineData("Characters/LYRA/saves/slot_1/SLOT_1.DAS")]
    [InlineData(Good)]
    [InlineData("Characters/Lyra/Saves/slot_1")]
    [InlineData(Good + "/more.das")]
    public void Check_TwoEntriesForOnePlace_RefuseTheWholeBackup(string entry)
    {
        AssertRefused(Check(SaveBackupEntryRules.ManifestName, Good, entry));
    }

    [Fact]
    public void Check_NoManifest_OrTwo_IsNotABackup()
    {
        AssertRefused(Check(Good));
        AssertRefused(Check(SaveBackupEntryRules.ManifestName, SaveBackupEntryRules.ManifestName, Good));
    }

    [Fact]
    public void Check_ASizeBelowNothing_IsRefused()
    {
        AssertRefused(SaveBackupEntryRules.Check([Entry(SaveBackupEntryRules.ManifestName), Entry(Good) with { SizeBytes = -1 }]));
    }

    private static void AssertRefused(Result<IReadOnlyList<SaveBackupEntry>> result) => Assert.Equal(DiagnosticCodes.SaveBackupUnsafeEntry, result.Error?.Code);

    private static Result<IReadOnlyList<SaveBackupEntry>> Check(params string[] names) => SaveBackupEntryRules.Check([.. names.Select(Entry)]);

    private static SaveBackupEntry Entry(string name) => new(name, 1, DateTimeOffset.UnixEpoch);
}
