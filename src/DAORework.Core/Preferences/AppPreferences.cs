namespace DAORework.Core.Preferences;

/// <summary>
/// The user's choices about the app itself, kept apart from the launch profiles (ADR-0016, ADR-0017): the app-wide look
/// and a look per profile. A look is named by id; the App owns which ids exist and falls back for one it does not know.
/// </summary>
public sealed record AppPreferences
{
    /// <summary>The schema of <c>preferences.json</c> (SDD §8.4). Bump it together with a migrator.</summary>
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    /// <summary>Gets the app-wide look's id, such as <c>witch-of-the-wilds</c>. Null means the default.</summary>
    public string? Look { get; init; }

    /// <summary>
    /// Gets a value indicating whether the cozy guide was skipped or finished (ADR-0051 §6). Missing from an older file,
    /// it reads as not closed, so the field needs no new schema.
    /// </summary>
    public bool GuideClosed { get; init; }

    /// <summary>
    /// Gets a value indicating whether the first run's Hall is open: a first profile was made and <i>Start the guide</i>
    /// not yet pressed (ADR-0072 §2). Missing, it reads as closed, so a player from before the Hall never meets it.
    /// </summary>
    public bool HallOpen { get; init; }

    /// <summary>Gets a value indicating whether Mods shows picture cards rather than rows (ADR-0050 §5). Missing, it reads as rows.</summary>
    public bool ModsAsCards { get; init; }

    /// <summary>
    /// Gets a value indicating whether the names of what a mod adds show as its files write them rather than tidied
    /// (ADR-0069 §2). Missing from an older file, it reads as tidied, so the field needs no new schema.
    /// </summary>
    public bool NamesAsWritten { get; init; }

    /// <summary>Gets whether the window's pictures move (ADR-0057 §4). Missing, it follows Windows.</summary>
    public MotionChoice Motion { get; init; }

    /// <summary>Gets what is behind the header (ADR-0065 §1). Missing, it is the look's own.</summary>
    public HeaderChoice Header { get; init; }

    /// <summary>Gets whose colours a header of the player's own is drawn in (ADR-0065 §4). Missing, its own.</summary>
    public HeaderColours HeaderColours { get; init; }

    /// <summary>Gets what the player's own header's file was called, or null when none was ever chosen.</summary>
    public string? HeaderName { get; init; }

    /// <summary>
    /// Gets how many save backups Saves keeps. Null, as in an older file, means the default, so the field needs no new
    /// schema.
    /// </summary>
    public int? BackupsKept { get; init; }

    /// <summary>Gets the look of each launch profile that has its own, by profile name (ADR-0017).</summary>
    public IReadOnlyDictionary<string, string> ProfileLooks { get; init; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}
