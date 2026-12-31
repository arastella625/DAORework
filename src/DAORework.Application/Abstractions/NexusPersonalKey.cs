namespace DAORework.Application.Abstractions;

/// <summary>
/// The tester's own Nexus API key, in the test build only (ADR-0074 §7). It is held here until the window closes: never
/// saved, never logged, and read only by the Nexus client. A class, not a record, so that printing it shows no key.
/// </summary>
public sealed class NexusPersonalKey
{
    private const int MaxLength = 1000;

    public string Value { get; set; } = string.Empty;

    /// <summary>Gets a value indicating whether it could be a key: something typed, with only letters a request header can carry.</summary>
    public bool IsUsable => Value.Length is > 0 and <= MaxLength && Value.All(c => c is > ' ' and <= '~');
}
