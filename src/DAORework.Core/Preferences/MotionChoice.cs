namespace DAORework.Core.Preferences;

/// <summary>Whether the window's pictures move (ADR-0057 §4).</summary>
public enum MotionChoice
{
    /// <summary>As Windows' own <i>Animation effects</i> says. The default.</summary>
    FollowWindows,

    On,

    Off,
}
