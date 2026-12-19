using DAORework.Core.Mods.Conflicts;
using DAORework.Core.Mods.Library;
using Xunit;

namespace DAORework.Core.Tests.Mods;

/// <summary>What a mod's row says about the files it shares (P2.6-33).</summary>
public sealed class ConflictMarksTests
{
    [Fact]
    public void For_AWinnerALoserAndBoth()
    {
        var marks = ConflictMarks.For([Conflict("a.dds", "b", "1", ("a", "2")), Conflict("c.dds", "c", "1", ("b", "2"))], []);

        Assert.Equal("loses", marks["a"].Mark);
        Assert.Equal("wins and loses", marks["b"].Mark);
        Assert.Equal("wins", marks["c"].Mark);
        Assert.All(marks.Values, m => Assert.False(m.CouldBreakQuests)); // Textures only change how things look.
    }

    [Fact]
    public void For_IdenticalCopies_AreNotMarked()
    {
        Assert.Empty(ConflictMarks.For([Conflict("a.ncs", "b", "1", ("a", "1"))], []));
    }

    [Fact]
    public void For_AScriptTwoModsShip_CouldBreakQuests_ForBoth()
    {
        var marks = ConflictMarks.For([Conflict("party.ncs", "b", "1", ("a", "2")), Conflict("face.dds", "d", "1", ("c", "2"))], []);

        Assert.True(marks["a"].CouldBreakQuests);
        Assert.True(marks["b"].CouldBreakQuests);
        Assert.False(marks["c"].CouldBreakQuests);
    }

    [Fact]
    public void For_AConversationInsideArchives_CouldBreakQuests_AndNobodyIsSaidToWin()
    {
        var marks = ConflictMarks.For([], [new PackedConflict("alistair.dlg", ["a", "b"]), new PackedConflict("head.mmh", ["c", "d"])]);

        Assert.Equal(["a", "b"], marks.Keys.Order(StringComparer.Ordinal));
        Assert.All(marks.Values, m => Assert.Equal(new ModOverlap(null, CouldBreakQuests: true), m));
    }

    private static OverrideConflict Conflict(string name, string winner, string sha, (string Mod, string Sha) other) =>
        new(name, File(name, winner, sha), [File(name, other.Mod, other.Sha)]);

    private static DeployedFile File(string name, string mod, string sha) =>
        new(mod, new LibraryModFile(name, 1, sha), $"packages/core/override/DAORework/{mod}/{name}", IsOverride: true);
}
