namespace DAORework.Core.Mods;

/// <summary>
/// Home's one headline, sentence and button (ADR-0050 §1), from the next step <see cref="NextMoves"/> weighs and the last
/// check of the game. What blocks everything comes first, then what stops the game, then the next step on the way, and
/// only then whether it is ready. Pure.
/// </summary>
public static class HomeHeadlines
{
    /// <summary>What <i>Welcome</i> says (ADR-0072 §1): its button makes the first profile, which looks for the game.</summary>
    public const string Welcome = "DAORework looks after your Dragon Age: Origins mods. First, it needs to find your game.";

    /// <summary>Gets what Home says until the game has been checked, and while a profile loads.</summary>
    public static HomeHeadline Checking { get; } = new(HomeHeadlineKind.Checking, "Checking your game", "It takes a moment. You can carry on meanwhile.", null, HomeButton.None);

    /// <param name="move">The next step, from <see cref="NextMoves.For"/>.</param>
    /// <param name="check">The last check of the game, or null while it is running.</param>
    /// <param name="modsOn">How many mods are on.</param>
    /// <param name="modsNeedALook">Whether a tile on Mods needs a look: the game starts all the same, but something may need the player.</param>
    public static HomeHeadline For(NextMove move, GameCheck? check, int modsOn, bool modsNeedALook = false)
    {
        ArgumentNullException.ThrowIfNull(move);
        return (move.Kind, check) switch
        {
            (NextMoveKind.SetUpTheGame, _) => new(HomeHeadlineKind.Welcome, "Welcome", Welcome, "Find your game", HomeButton.FindYourGame),
            (NextMoveKind.SettleTheLastChange, _) => new(HomeHeadlineKind.ChangeStopped, "A change stopped", "Your last change stopped part way. Finish it or put it back, and you can carry on.", "Finish it", HomeButton.FinishTheChange, "Put it back"),
            (_, { Failed: true }) => new(HomeHeadlineKind.NotReady, "Not ready yet", "The game couldn't be checked. Troubleshooting says why.", "See what's wrong", HomeButton.SeeProblems),
            (_, { Problems: > 0 } found) => new(HomeHeadlineKind.NotReady, "Not ready yet", $"{Problems(found.Problems)} to fix before the game can start.", "See what's wrong", HomeButton.SeeProblems),
            (not (NextMoveKind.Play or NextMoveKind.TurnOnMods), _) => OneThingFirst(move),
            (_, null) => Checking,
            (_, { ModsElsewhere: true }) => new(HomeHeadlineKind.ReadyWithoutMods, "Ready to play, without your mods", "The game reads another documents folder, so your mods don't reach it.", "Game folders", HomeButton.GameFolders),
            (NextMoveKind.TurnOnMods, _) => new(HomeHeadlineKind.ReadyWithoutMods, "Ready to play, without your mods", "Your mods are all off, so the game starts as it came.", "Turn mods on", HomeButton.TakeNextMove),
            _ => new(HomeHeadlineKind.Ready, "Ready to play", $"{Mods(modsOn)} on, and the game has been checked. {(modsNeedALook ? "Something on Mods needs a look." : "Nothing needs you. Enjoy the game.")}", "See your mods", HomeButton.SeeMods),
        };
    }

    // The step itself is the sentence; a step whose card on Mods needs no button still gets one here, to take the player there.
    private static HomeHeadline OneThingFirst(NextMove move) =>
        new(HomeHeadlineKind.OneThingFirst, "One thing first", $"{move.Title}.{Why(move.Kind)}", move.Button ?? "Go to Mods", HomeButton.TakeNextMove);

    private static string Why(NextMoveKind kind) =>
        kind == NextMoveKind.TakeOverWhatIsInTheGame ? " Take them over, and you can turn them off or undo them like any other." : string.Empty;

    private static string Mods(int on) => on == 1 ? "1 mod is" : $"{on} mods are";

    private static string Problems(int count) => count == 1 ? "1 problem" : $"{count} problems";
}
