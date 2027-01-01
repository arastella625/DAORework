namespace DAORework.Application.Abstractions;

/// <summary>Whether the player's system plays animations (ADR-0057 §3). Implemented in Infrastructure; faked in tests.</summary>
public interface ISystemAnimations
{
    /// <summary>Gets a value indicating whether they are on. Read afresh each time, as the player can change it while DAORework is open.</summary>
    bool AreOn { get; }
}
