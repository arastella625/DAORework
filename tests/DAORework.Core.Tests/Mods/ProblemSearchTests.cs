using DAORework.Core.Mods.Troubleshooting;
using Xunit;

namespace DAORework.Core.Tests.Mods;

public sealed class ProblemSearchTests
{
    private static readonly string[] _mods = [.. Enumerable.Range(0, 137).Select(i => $"mod{i}")];

    [Fact]
    public void Answer_WithOneCauseAmong137_FindsEachOneWithinNineRounds()
    {
        foreach (var culprit in _mods)
        {
            var (found, rounds) = Run(ProblemSearch.Start(_mods), culprit);

            Assert.Equal(ProblemSearchEnd.Found, found.End);
            Assert.Equal(culprit, found.Culprit);
            Assert.InRange(rounds, 1, 9);
        }
    }

    [Fact]
    public void Answer_TheProblemNeverGoes_EndsOnNotOneOfYourMods_AfterOneMoreRound()
    {
        var (found, rounds) = Run(ProblemSearch.Start(_mods), culprit: null);

        Assert.Equal(ProblemSearchEnd.NotFound, found.End);
        Assert.Null(found.Culprit);
        Assert.InRange(rounds, 8, 9);
    }

    [Fact]
    public void Start_TurnsOffHalf_AndKeepsThePlayersOrder()
    {
        var search = ProblemSearch.Start(["a", "b", "c", "d", "e"]);

        Assert.Equal(["d", "e"], search.Off);
        Assert.Equal(["a", "b", "c"], search.Keeping());
    }

    [Fact]
    public void Answer_EveryRound_KeepsAllButTheHalfBeingTested_SoAModsNeedsStayOn()
    {
        var next = ProblemSearch.Start(["a", "b", "c", "d"]).Answer(stillHappens: true);

        Assert.Equal(["a", "b"], next.Suspects);
        Assert.Equal(["a", "c", "d"], next.Keeping());
    }

    [Fact]
    public void Start_LeavingLooksOn_TestsOnlyTheRest_AndRemembersWhatItLeftOn()
    {
        var search = ProblemSearch.Start(["a", "Looks", "b"], ["looks", "not-on"]);

        Assert.Equal(["Looks"], search.LeftOn);
        Assert.Equal(["a", "b"], search.Tested());
        Assert.Equal(["a", "b"], search.Answer(stillHappens: true).Tested());
        Assert.Equal(["a", "Looks", "b"], ProblemSearch.Start(["a", "Looks", "b"]).Tested());
    }

    [Fact]
    public void Start_OneMod_TestsThatMod()
    {
        var search = ProblemSearch.Start(["only"]);

        Assert.Empty(search.Keeping());
        Assert.Equal("only", search.Answer(stillHappens: false).Culprit);
        Assert.Equal(ProblemSearchEnd.NotFound, search.Answer(stillHappens: true).End);
    }

    [Fact]
    public void RoundsLeft_StartsAtSevenMoreFor137() => Assert.Equal(7, ProblemSearch.Start(_mods).RoundsLeft());

    [Fact]
    public void Start_LeavingLooksOn_OnlySuspectsTheRest_AndStillKeepsThemOn()
    {
        var search = ProblemSearch.Start(["a", "look", "b", "c"], ["look"]);

        Assert.Equal(["a", "b", "c"], search.Suspects);
        Assert.Contains("look", search.Keeping());
    }

    [Fact]
    public void PlainCheck_TurnsOffEverything_EvenWhatTheRoundsLeaveOn() =>
        Assert.Empty(ProblemSearch.WithPlainCheck(["a", "look"], ["look"]).Keeping());

    [Fact]
    public void PlainCheck_ProblemGone_ProvesItIsAMod_SoNoLastCheckIsNeeded()
    {
        var search = ProblemSearch.WithPlainCheck(["a", "b"]).Answer(stillHappens: false);

        Assert.False(search.PlainCheck);
        Assert.Equal(1, search.Round);
        Assert.Equal("a", search.Answer(stillHappens: true).Culprit);
    }

    [Fact]
    public void PlainCheck_ProblemGoneWithLooksLeftOut_ProvesNothingAboutTheRest() =>
        Assert.False(ProblemSearch.WithPlainCheck(["a", "b", "look"], ["look"]).Answer(stillHappens: false).Proven);

    private static (ProblemSearch Search, int Rounds) Run(ProblemSearch search, string? culprit)
    {
        var rounds = 0;
        while (search.End == ProblemSearchEnd.None)
        {
            rounds++;
            search = search.Answer(stillHappens: culprit is null || search.Keeping().Contains(culprit));
        }

        return (search, rounds);
    }
}
