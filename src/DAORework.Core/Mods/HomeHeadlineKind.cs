namespace DAORework.Core.Mods;

/// <summary>Home's one headline (ADR-0050 §1, ADR-0066 §2, docs/VOICE.md). The last three are <see cref="HomeMoments"/>.</summary>
public enum HomeHeadlineKind
{
    Welcome,
    OneThingFirst,
    ChangeStopped,
    NotReady,
    Checking,
    ReadyWithoutMods,
    Ready,
    MakingChanges,
    Done,
    Starting,
}
