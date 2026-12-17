namespace DAORework.Core.Mods;

/// <summary>What Home's card says for a moment, in place of its headline: while a change is made, once it's in, and as the game starts (ADR-0066 §2).</summary>
public static class HomeMoments
{
    public static HomeHeadline MakingChanges { get; } =
        new(HomeHeadlineKind.MakingChanges, "Making your changes", "The doors are shut until it's done.", null, HomeButton.None);

    public static HomeHeadline Done { get; } =
        new(HomeHeadlineKind.Done, "Done", "Your change is in. You can undo it in History.", "See your mods", HomeButton.SeeMods);

    public static HomeHeadline Starting { get; } =
        new(HomeHeadlineKind.Starting, "Starting your game", "Have a good time in Ferelden.", null, HomeButton.None);
}
