namespace DAORework.Core.Headers;

/// <summary>Where a layer of a player's own header is drawn, and whether it drifts (ADR-0065 §3).</summary>
public enum HeaderLayerPlace
{
    /// <summary>Once, in the middle, staying put: any layer whose name isn't one of the others.</summary>
    Middle,

    /// <summary>Repeated sideways from the middle, staying put.</summary>
    Ground,

    /// <summary>Repeated sideways, drifting slowest.</summary>
    Far,

    /// <summary>Repeated sideways, drifting faster than <see cref="Far"/>.</summary>
    Near,

    /// <summary>Repeated sideways, drifting fastest.</summary>
    Air,
}
