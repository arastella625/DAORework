using DAORework.Core.Headers;

namespace DAORework.App.Controls;

/// <summary>
/// Where a header of the player's own has got to (ADR-0065 §3 and §5): which frame shows, at the file's own timing, and
/// how far its layers have drifted. Once something else has moved long enough to stop it, it's back on its first frame.
/// </summary>
internal sealed class OwnHeaderPlayer
{
    private readonly EasedDrift _drift = new();
    private TimeSpan _inFrame;

    /// <summary>Gets the frame shown; 0 is the still's.</summary>
    public int Frame { get; private set; }

    /// <summary>Gets how long the layers have drifted, in seconds at full pace; 0 is the still.</summary>
    public double Drifted => _drift.Seconds;

    /// <returns>How fast a layer drifts to the left, in pixels a second (ADR-0058 §3); 0 stays put.</returns>
    public static int SpeedOf(HeaderLayerPlace place) => place switch
    {
        HeaderLayerPlace.Far => 2,
        HeaderLayerPlace.Near => 4,
        HeaderLayerPlace.Air => 6,
        _ => 0,
    };

    /// <returns>Whether <paramref name="picture"/> has anything that moves.</returns>
    public static bool Moves(HeaderPicture picture) => picture.FrameTimes.Count > 1 || picture.Layers.Any(layer => SpeedOf(layer.Place) > 0);

    /// <summary>Moves on by <paramref name="elapsed"/>, easing to a stop when it <paramref name="holds"/>.</summary>
    /// <returns>False once it has stopped, until it needn't hold.</returns>
    public bool Step(HeaderPicture picture, TimeSpan elapsed, bool holds)
    {
        if (!_drift.Step(elapsed, holds))
        {
            (Frame, _inFrame) = (0, TimeSpan.Zero);
            return false;
        }

        for (_inFrame += elapsed; _inFrame >= picture.FrameTimes[Frame]; Frame = (Frame + 1) % picture.FrameTimes.Count)
        {
            _inFrame -= picture.FrameTimes[Frame];
        }

        return true;
    }

    /// <returns>How long the frame shown has left.</returns>
    public TimeSpan Left(HeaderPicture picture) => picture.FrameTimes[Frame] - _inFrame;

    /// <summary>Goes back to the still.</summary>
    public void Rest()
    {
        _drift.Reset();
        (Frame, _inFrame) = (0, TimeSpan.Zero);
    }
}
