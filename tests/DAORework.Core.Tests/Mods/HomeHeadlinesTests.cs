using DAORework.Core.Diagnostics;
using DAORework.Core.Mods;
using Xunit;

namespace DAORework.Core.Tests.Mods;

/// <summary>Home's one headline, sentence and button (P2.10-02, ADR-0050 §1).</summary>
public sealed class HomeHeadlinesTests
{
    private static readonly GameCheck _clean = new(0, false);

    public static TheoryData<NextMoveKind, GameCheck?, HomeHeadlineKind> Order => new()
    {
        { NextMoveKind.SetUpTheGame, new GameCheck(3, false), HomeHeadlineKind.Welcome },
        { NextMoveKind.SettleTheLastChange, new GameCheck(3, false), HomeHeadlineKind.ChangeStopped },
        { NextMoveKind.TakeOverWhatIsInTheGame, new GameCheck(1, false), HomeHeadlineKind.NotReady },
        { NextMoveKind.Play, GameCheck.CouldNotRun, HomeHeadlineKind.NotReady },
        { NextMoveKind.Play, new GameCheck(1, true), HomeHeadlineKind.NotReady },
        { NextMoveKind.TakeOverWhatIsInTheGame, null, HomeHeadlineKind.OneThingFirst },
        { NextMoveKind.TurnOnMods, _clean, HomeHeadlineKind.ReadyWithoutMods },
        { NextMoveKind.TurnOnMods, null, HomeHeadlineKind.Checking },
        { NextMoveKind.TurnOnMods, new GameCheck(0, true), HomeHeadlineKind.ReadyWithoutMods },
        { NextMoveKind.AddMods, _clean, HomeHeadlineKind.OneThingFirst },
        { NextMoveKind.Play, null, HomeHeadlineKind.Checking },
        { NextMoveKind.Play, new GameCheck(0, true), HomeHeadlineKind.ReadyWithoutMods },
        { NextMoveKind.Play, _clean, HomeHeadlineKind.Ready },
    };

    [Theory]
    [MemberData(nameof(Order))]
    public void For_WhatBlocksEverything_ComesFirst_ThenWhatStopsTheGame_ThenTheNextStep(NextMoveKind move, GameCheck? check, HomeHeadlineKind expected)
    {
        Assert.Equal(expected, For(Move(move), check).Kind);
    }

    [Fact]
    public void For_OneThingFirst_SaysTheStep_AndKeepsItsButton()
    {
        var headline = For(Move(NextMoveKind.TakeOverWhatIsInTheGame), _clean);

        Assert.Equal("One thing first", headline.Title);
        Assert.Equal("3 mods are in your game. Take them over, and you can turn them off or undo them like any other.", headline.Sentence);
        Assert.Equal("Take them over", headline.Button);
        Assert.Equal(HomeButton.TakeNextMove, headline.Action);
    }

    [Fact]
    public void For_NoProfile_SaysWelcome_AndItsButtonFindsTheGame()
    {
        var headline = For(Move(NextMoveKind.SetUpTheGame), null);

        Assert.Equal(("Welcome", "Find your game"), (headline.Title, headline.Button));
        Assert.Equal(HomeButton.FindYourGame, headline.Action); // New profile…, which looks for it: not Game folders.
    }

    [Fact]
    public void For_AStepWithNoButtonOnMods_StillHasOneOnHome()
    {
        Assert.Equal("Go to Mods", For(Move(NextMoveKind.FinishVortexMove), _clean).Button);
    }

    [Fact]
    public void For_EveryHeadlineButChecking_HasOneButton()
    {
        foreach (var row in Order)
        {
            var headline = For(Move((NextMoveKind)row[0]), (GameCheck?)row[1]);
            Assert.Equal(headline.Kind == HomeHeadlineKind.Checking, headline.Button is null);
        }
    }

    [Fact]
    public void For_AllModsOff_SaysTheGameStartsAsItCame_AndOffersThem()
    {
        var headline = For(Move(NextMoveKind.TurnOnMods), _clean);

        Assert.Equal("Your mods are all off, so the game starts as it came.", headline.Sentence);
        Assert.Equal("Turn mods on", headline.Button);
        Assert.Equal(HomeButton.TakeNextMove, headline.Action);

        // Where the game reads another folder, turning them on wouldn't help.
        Assert.Equal(HomeButton.GameFolders, For(Move(NextMoveKind.TurnOnMods), new GameCheck(0, true)).Action);
    }

    [Fact]
    public void For_Ready_CountsTheModsThatAreOn_AndLeavesPlayToTheHeader()
    {
        var headline = HomeHeadlines.For(Move(NextMoveKind.Play), _clean, 1);

        Assert.StartsWith("1 mod is on, and the game has been checked.", headline.Sentence, StringComparison.Ordinal);
        Assert.StartsWith("12 mods are on", HomeHeadlines.For(Move(NextMoveKind.Play), _clean, 12).Sentence, StringComparison.Ordinal);
        Assert.Equal(HomeButton.SeeMods, headline.Action);
    }

    [Fact]
    public void For_Ready_WhileSomethingOnModsNeedsALook_SaysSo()
    {
        var headline = HomeHeadlines.For(Move(NextMoveKind.Play), _clean, 12, modsNeedALook: true);

        Assert.Equal("Ready to play", headline.Title); // The game starts all the same.
        Assert.Equal("12 mods are on, and the game has been checked. Something on Mods needs a look.", headline.Sentence);
        Assert.Equal(HomeButton.SeeMods, headline.Action);
    }

    [Fact]
    public void For_AChangeThatStopped_HasTwoWaysOut_AndNothingElseDoes()
    {
        var stopped = For(Move(NextMoveKind.SettleTheLastChange), _clean);

        Assert.Equal(("Finish it", "Put it back", HomeButton.FinishTheChange), (stopped.Button, stopped.OtherButton, stopped.Action));
        Assert.All(Order.Where(row => (HomeHeadlineKind)row[2] != HomeHeadlineKind.ChangeStopped), row =>
            Assert.Null(For(Move((NextMoveKind)row[0]), (GameCheck?)row[1]).OtherButton));
    }

    [Fact]
    public void For_Problems_AreCountedAsAPersonWould()
    {
        Assert.Equal("1 problem to fix before the game can start.", For(Move(NextMoveKind.Play), new GameCheck(1, false)).Sentence);
        Assert.Equal("2 problems to fix before the game can start.", For(Move(NextMoveKind.Play), new GameCheck(2, false)).Sentence);
    }

    [Fact]
    public void For_ACheckThatCouldNotRun_SaysSo_AndOpensTroubleshooting()
    {
        var headline = For(Move(NextMoveKind.Play), GameCheck.CouldNotRun);

        Assert.Equal("The game couldn't be checked. Troubleshooting says why.", headline.Sentence);
        Assert.Equal(HomeButton.SeeProblems, headline.Action);
    }

    [Fact]
    public void From_CountsErrorsOnly_AndNoticesTheDocumentsFolder()
    {
        var check = GameCheck.From(
        [
            new DiagnosticIssue(DiagnosticSeverity.Error, "DAO_X", "Stops it"),
            new DiagnosticIssue(DiagnosticSeverity.Warning, DiagnosticCodes.DocumentsNotTheGames, "Elsewhere"),
            new DiagnosticIssue(DiagnosticSeverity.Info, "DAO_Y", "Fine"),
        ]);

        Assert.Equal(new GameCheck(1, true), check);
    }

    private static HomeHeadline For(NextMove move, GameCheck? check) => HomeHeadlines.For(move, check, 1);

    // The moves' own words, as NextMoves says them for a player with 3 mods in the game and 5 in the Library.
    private static NextMove Move(NextMoveKind kind) => kind switch
    {
        NextMoveKind.SetUpTheGame => NextMoves.For(new NextMoveFacts(false, false, false, 0, 0, 0)),
        NextMoveKind.SettleTheLastChange => NextMoves.For(new NextMoveFacts(true, true, false, 0, 0, 0)),
        NextMoveKind.FinishVortexMove => NextMoves.For(new NextMoveFacts(true, false, true, 0, 0, 0)),
        NextMoveKind.TakeOverWhatIsInTheGame => NextMoves.For(new NextMoveFacts(true, false, false, 3, 5, 0)),
        NextMoveKind.AddMods => NextMoves.For(new NextMoveFacts(true, false, false, 0, 0, 0)),
        NextMoveKind.TurnOnMods => NextMoves.For(new NextMoveFacts(true, false, false, 0, 5, 0)),
        _ => NextMoves.For(new NextMoveFacts(true, false, false, 0, 5, 1)),
    };
}
