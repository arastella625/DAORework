namespace DAORework.Core.Mods.Nexus;

/// <summary>
/// <c>nexus-checks.json</c> (ADR-0074): whether the player said yes to asking Nexus, when it may be asked again after it
/// asked us to slow down, and its answers by the download's MD5. Never a key.
/// </summary>
public sealed record NexusChecks
{
    public const int CurrentSchemaVersion = 1;

    /// <summary>The longest wait taken from Nexus, so a wrong answer or clock can't stop the check for good.</summary>
    public static readonly TimeSpan LongestWait = TimeSpan.FromHours(24);

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public bool Allowed { get; init; }

    public DateTimeOffset? AskAgainAtUtc { get; init; }

    public IReadOnlyDictionary<string, NexusAnswer> Answers { get; init; } = new Dictionary<string, NexusAnswer>(StringComparer.Ordinal);

    /// <returns>How long Nexus still wants no questions, or null when it may be asked.</returns>
    public TimeSpan? WaitAt(DateTimeOffset now) => AskAgainAtUtc - now is { } wait && wait > TimeSpan.Zero && wait <= LongestWait ? wait : null;
}
