using DAORework.App.ViewModels;
using DAORework.Core.Mods.Conflicts;
using DAORework.Core.Mods.Planning;
using Xunit;

namespace DAORework.App.Tests;

/// <summary><i>Where mods overlap</i> (ADR-0050 §5): the most serious first, and what can't hurt folded.</summary>
public sealed class OverlapSectionsTests
{
    private static readonly FileConflictRow _quest = Row("party.ncs", SharedFileImpact.CouldBreakQuests);
    private static readonly FileConflictRow _look = Row("face.dds", SharedFileImpact.Looks);
    private static readonly FileConflictRow _other = Row("notes.xyz", SharedFileImpact.Other);
    private static readonly FileConflictRow _combined = Row("chargenmorphcfg.xml", SharedFileImpact.Other) with { IsCombined = true };

    [Fact]
    public void Show_SortsEachFileIntoItsSection()
    {
        var sections = new OverlapSections();

        sections.Show([_look, _combined, _other, _quest]);

        Assert.Equal([_quest], sections.Risky);
        Assert.Equal([_combined], sections.Combined);
        Assert.Equal([_other], sections.Other);
        Assert.Equal([_look], sections.Harmless);
        Assert.Equal("1 file only changes how things look.", sections.HarmlessLine);
    }

    [Fact]
    public void Show_AScriptThatIsTheSameInEach_CantHurt()
    {
        var sections = new OverlapSections();

        sections.Show([_quest with { SameContent = true }, _look with { FileCount = 40 }]);

        Assert.False(sections.HasRisky);
        Assert.Equal("41 files can't hurt: only looks, or the same in each mod.", sections.HarmlessLine); // Files, as the summary above it counts.
    }

    [Fact]
    public void TheHarmlessOnes_AreFolded_UntilShow()
    {
        var sections = new OverlapSections();
        sections.Show([_look]);
        Assert.False(sections.ShowsHarmless);
        Assert.Equal("Show", sections.HarmlessLabel);

        sections.ToggleHarmlessCommand.Execute(null);

        Assert.True(sections.ShowsHarmless);
        Assert.Equal("Hide", sections.HarmlessLabel);
    }

    [Fact]
    public void FilesInArchives_PastTheMostRows_KeepTheRiskOfTheWorstLeftOver()
    {
        var packed = Enumerable.Range(0, 60).Select(i => new PackedConflict($"quest_{i}.dlg", [$"a{i}", $"b{i}"])).ToList();

        var rows = PackedRows.For(packed, new Dictionary<string, string>());

        Assert.Equal(51, rows.Count);
        Assert.All(rows, r => Assert.True(r.IsRisky));
        Assert.Equal(60, rows.Sum(r => r.FileCount));
    }

    [Fact]
    public void ManyFilesTheSameModsShare_NameTheRiskyOneFirst()
    {
        var group = new SharedFileGroup("A wins over B", "4 textures and 1 script", ["a.dds", "b.dds", "c.dds", "d.dds", "party.ncs"], SameContent: false);

        var row = FileConflictRow.From(group);

        Assert.True(row.IsRisky);
        Assert.Equal("party.ncs, a.dds, b.dds and 2 more.", row.Detail);
        Assert.Equal(5, row.FileCount);
    }

    private static FileConflictRow Row(string file, SharedFileImpact impact) => new(file, "A wins", "Also in B.") { Impact = impact };
}
