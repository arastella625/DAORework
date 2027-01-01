namespace DAORework.App.Controls;

/// <summary>
/// How long what's behind the header has drifted (ADR-0058 §3). It eases in and out over half a second, and holds while
/// something else in the window moves.
/// </summary>
internal sealed class EasedDrift
{
    private const double SecondsToEase = 0.5;

    private double _pace;

    /// <summary>Gets the seconds it has drifted at full pace; 0 is the still.</summary>
    public double Seconds { get; private set; }

    /// <summary>Moves on by <paramref name="elapsed"/>, easing to a stop when it <paramref name="holds"/>.</summary>
    /// <returns>False once it has stopped, until it needn't hold.</returns>
    public bool Step(TimeSpan elapsed, bool holds)
    {
        var most = elapsed.TotalSeconds / SecondsToEase;
        _pace = Math.Clamp(holds ? 0 : 1, _pace - most, _pace + most);
        Seconds += _pace * elapsed.TotalSeconds;
        return _pace > 0;
    }

    /// <summary>Goes back to the still.</summary>
    public void Reset() => (Seconds, _pace) = (0, 0);
}
