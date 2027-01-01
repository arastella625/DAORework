using DAORework.Core.Mods.Backups;
using DAORework.Core.Mods.Planning;
using Xunit;

namespace DAORework.Core.Tests.Mods.Backups;

public sealed class OptionChangesTests
{
    [Fact]
    public void Between_AnotherOption_NamesItsMod()
    {
        var changed = OptionChanges.Between(Record(["hair", "robe"], ("robe", "red")), Record(["hair", "robe"], ("robe", "purple")));

        Assert.Equal(["robe"], changed);
        Assert.Equal("Changed the options of ROBE", OptionChanges.Describe(changed, id => id.ToUpperInvariant()));
        Assert.Equal("Changed the options of 2 mods", OptionChanges.Describe(["hair", "robe"], id => id));
    }

    [Fact]
    public void Between_AModTurnedOnOrMoved_OrTheSameOptions_NamesNone()
    {
        var before = Record(["hair", "robe"], ("robe", "red"));

        Assert.Empty(OptionChanges.Between(before, before));
        Assert.Empty(OptionChanges.Between(before, Record(["robe", "hair"], ("robe", "purple"))));
        Assert.Empty(OptionChanges.Between(Record(["hair"]), Record(["hair", "robe"], ("robe", "red"))));
        Assert.Empty(OptionChanges.Between(before, Record(["hair", "robe"], ("robe", "red"), ("off", "blue")))); // Kept for a mod that is off.
    }

    private static DeploymentRecord Record(string[] active, params (string Mod, string Option)[] picks) =>
        new(active, [], []) { Picks = [.. picks.Select(p => new ModPick(p.Mod, "colour", p.Option))] };
}
