namespace DAORework.App.Tests.Fakes;

/// <summary>The system's clock, which a test can move on, as when the window is left open overnight.</summary>
internal sealed class ShiftedClock : TimeProvider
{
    /// <summary>Gets or sets how far ahead of the system's clock it is.</summary>
    public TimeSpan Ahead { get; set; }

    public override DateTimeOffset GetUtcNow() => System.GetUtcNow() + Ahead;
}
