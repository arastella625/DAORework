namespace DAORework.App.ViewModels;

/// <summary>What a suggested next step leads to (ROADMAP P2.5-07). Each one opens a plan; none applies anything by itself.</summary>
public enum NextStepKind
{
    ApplyLargeAddressAware,
    InstallDxvk,
    MoveFromVortex,

    /// <summary>The profile's documents folder isn't the game's (P2.6-75, ADR-0046); opens <i>Game folders</i>.</summary>
    ChooseGameDocumentsFolder,

    /// <summary>Mods are waiting in the downloads folder (ADR-0034); opens the Library, where they are offered.</summary>
    SeeNewDownloads,

    /// <summary>A mod is on, so one could be the cause of trouble (P2.6-33); opens <i>Find the problem mod</i>.</summary>
    FindProblemMod,
}

/// <summary>One step in <i>Worth a look</i> on Home: why it is suggested, and the button that starts it.</summary>
public sealed record NextStep(NextStepKind Kind, string Title, string Detail, string Action);
