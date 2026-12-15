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
