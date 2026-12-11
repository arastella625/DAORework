using DAORework.App.ViewModels;
using DAORework.Core.Mods.Conflicts;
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
        Assert.Equal("1 overlap that only changes how things look.", sections.HarmlessLine);
        Assert.Equal("Combined", _combined.Badge);
    }

    [Fact]
    public void Show_AScriptThatIsTheSameInEach_CantHurt()
    {
        var sections = new OverlapSections();

        sections.Show([_quest with { SameContent = true }, _look]);

        Assert.False(sections.HasRisky);
        Assert.Equal("2 overlaps that can't hurt: only looks, or the same in each mod.", sections.HarmlessLine);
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

    private static FileConflictRow Row(string file, SharedFileImpact impact) => new(file, "A wins", "Also in B.") { Impact = impact };
}
