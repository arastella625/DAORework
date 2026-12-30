namespace DAORework.Infrastructure.Mods;

/// <summary>The document <c>file-checks.json</c> holds.</summary>
public sealed record FileChecks(IReadOnlyList<SavedHash> Files)
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
}
