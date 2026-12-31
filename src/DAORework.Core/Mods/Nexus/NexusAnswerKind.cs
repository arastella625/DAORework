namespace DAORework.Core.Mods.Nexus;

/// <summary>What Nexus's answer comes to for the player (ADR-0074 §4).</summary>
public enum NexusAnswerKind
{
    /// <summary>Nexus doesn't have this exact file, which is ordinary for a mod from another site.</summary>
    NoMatch,

    /// <summary>The same file, and Nexus's scan found nothing.</summary>
    ScanPassed,

    /// <summary>The same file, not scanned, still waiting, or with a status DAORework doesn't know.</summary>
    NotScanned,

    /// <summary>The same file, too large for Nexus's scan.</summary>
    TooLarge,

    /// <summary>The same file, which Nexus's scan flagged.</summary>
    Quarantined,
}
