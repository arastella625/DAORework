using Avalonia;

namespace DAORework.App.Controls;

/// <summary>
/// Whether pictures may move here and in everything inside (ADR-0057 §3). The window sets it, from the player's choice
/// and whether the window is active. It is off unless set, so a picture nobody thought about is a still.
/// </summary>
public static class Motion
{
    public static readonly AttachedProperty<bool> IsOnProperty =
        AvaloniaProperty.RegisterAttached<Visual, bool>("IsOn", typeof(Motion), inherits: true);

    /// <summary>
    /// Defines how many pictures are playing a clip in this window. They count themselves on the window, and everything
    /// in it inherits the number, so the backdrop can hold still meanwhile: only one thing moves at a time (ADR-0057 §2).
    /// </summary>
    public static readonly AttachedProperty<int> ClipsPlayingProperty =
        AvaloniaProperty.RegisterAttached<Visual, int>("ClipsPlaying", typeof(Motion), inherits: true);

    public static int GetClipsPlaying(Visual visual)
    {
        ArgumentNullException.ThrowIfNull(visual);
        return visual.GetValue(ClipsPlayingProperty);
    }

    public static void SetClipsPlaying(Visual visual, int value)
    {
        ArgumentNullException.ThrowIfNull(visual);
        visual.SetValue(ClipsPlayingProperty, value);
    }

    public static bool GetIsOn(Visual visual)
    {
        ArgumentNullException.ThrowIfNull(visual);
        return visual.GetValue(IsOnProperty);
    }

    public static void SetIsOn(Visual visual, bool value)
    {
        ArgumentNullException.ThrowIfNull(visual);
        visual.SetValue(IsOnProperty, value);
    }
}
