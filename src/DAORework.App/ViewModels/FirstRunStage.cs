namespace DAORework.App.ViewModels;

/// <summary>Which of the first run's cards Home shows (ADR-0072), before the guide.</summary>
public enum FirstRunStage
{
    /// <summary>None: the guide or the headline shows.</summary>
    None,

    /// <summary>There's no profile yet.</summary>
    Welcome,

    /// <summary>The first profile's game is being checked, its lanterns lighting.</summary>
    Hall,

    /// <summary>The first check found no game.</summary>
    NoGame,
}
