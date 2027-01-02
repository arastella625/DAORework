namespace DAORework.Application.Common;

/// <summary>Where DAORework keeps its own data (SDD §8.5). Bound through <c>IOptions&lt;T&gt;</c>; tests set it directly.</summary>
public sealed class DaoReworkOptions
{
    public string AppDataDirectory { get; set; } = string.Empty;

    public string ProfilesDirectory => Path.Combine(AppDataDirectory, "profiles");

    public string ReportsDirectory => Path.Combine(AppDataDirectory, "reports");

    public string ModProfilesDirectory => Path.Combine(AppDataDirectory, "mod-profiles");

    public string LogsDirectory => Path.Combine(AppDataDirectory, "logs");

    /// <summary>Gets the app's own preferences, such as the theme (ADR-0016, ADR-0017).</summary>
    public string PreferencesFile => Path.Combine(AppDataDirectory, "preferences.json");

    /// <summary>Gets the hashes of files read before (ADR-0062 §5): a shortcut that can be deleted and is made again.</summary>
    public string FileChecksFile => Path.Combine(AppDataDirectory, "file-checks.json");

    /// <summary>Gets the custom looks: <c>looks\{lookId}\look.json</c> and the look's picture beside it (ADR-0017).</summary>
    public string LooksDirectory => Path.Combine(AppDataDirectory, "looks");

    /// <summary>Gets the copy of the picture the player put behind the header (ADR-0065 §2).</summary>
    public string HeaderPictureFile => Path.Combine(AppDataDirectory, "header", "picture");

    public string SaveBackupsDirectory => Path.Combine(AppDataDirectory, "save-backups");

    /// <summary>Gets the files held open while DAORework works on something no other copy of it may (ADR-0068): empty, and never in the game's folders.</summary>
    public string LocksDirectory => Path.Combine(AppDataDirectory, "locks");

    /// <summary>Gets where the backups of mod changes go, one folder per documents folder (ADR-0012, P2-04).</summary>
    public string DeploymentBackupsDirectory => Path.Combine(AppDataDirectory, "deployment-backups");

    /// <summary>Gets the mod library: each imported mod unchanged in <c>library\{modId}\</c> (ADR-0012).</summary>
    public string LibraryDirectory => Path.Combine(AppDataDirectory, "library");

    /// <summary>Gets the small copies of mods' pictures (ADR-0049 §5): a cache that can be deleted and is made again.</summary>
    public string ThumbnailsDirectory => Path.Combine(AppDataDirectory, "thumbnails");

    /// <summary>Gets where each documents folder's deployment record and apply journal are kept (ADR-0012, P2-05).</summary>
    public string NewDownloadsFile => Path.Combine(AppDataDirectory, "new-downloads.json");

    public string VortexHandoversDirectory => Path.Combine(AppDataDirectory, "vortex-handovers");

    /// <summary>Gets the folder of searches for the problem mod, one for each documents folder (ADR-0042).</summary>
    public string ProblemSearchesDirectory => Path.Combine(AppDataDirectory, "problem-searches");

    /// <summary>Gets the folder of recent games, one file for each documents folder (ADR-0043).</summary>
    public string PlayHistoryDirectory => Path.Combine(AppDataDirectory, "play-history");

    /// <summary>Gets where each link's real folder is remembered, so its record follows when the folder moves (ADR-0012, amended).</summary>
    public string FolderLinksDirectory => Path.Combine(AppDataDirectory, "folder-links");

    public string DeploymentsDirectory => Path.Combine(AppDataDirectory, "deployments");
}
