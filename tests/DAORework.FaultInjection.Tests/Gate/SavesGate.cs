namespace DAORework.FaultInjection.Tests.Gate;

/// <summary>
/// One run's starting point for putting saves back (ADR-0068): a backup of three saves, after which the player saved over
/// two, deleted one with its folder, and made one the backup lacks. The same made-up bytes every time.
/// </summary>
internal sealed class SavesGate : IDisposable
{
    private const string Profile = GateFixtures.Profile;

    private readonly GateFolders _folders = new();

    public SavesGate()
    {
        GateFixtures.Cli(_folders, "init", Profile);
        GateFixtures.Cli(_folders, "profile", "set-path", Profile, "documents", _folders.Documents);
        Write("Lyra/Saves/QuickSave/QuickSave.das", 1, 70_000);
        Write("Lyra/Saves/Slot_1/Slot_1.das", 2, 90_000);
        Write("Lyra/Saves/Slot_2/Slot_2.das", 3, 1_000);
        After = State();
        GateFixtures.Cli(_folders, "saves", "backup", Profile);
        Backup = Path.GetFileName(Directory.GetFiles(BackupsFolder, "*.zip").Single());
        Write("Lyra/Saves/QuickSave/QuickSave.das", 4, 80_000);
        Write("Lyra/Saves/Slot_1/Slot_1.das", 5, 60_000);
        Write("Lyra/Saves/Slot_9/Slot_9.das", 6, 2_000);
        Directory.Delete(Path.Combine(Characters, "Lyra", "Saves", "Slot_2"), recursive: true);
        Before = State();
        After = [.. After, .. Before.Where(line => line.Contains("Slot_9", StringComparison.Ordinal))]; // It isn't in the backup, so it stays.
    }

    /// <summary>Gets every save as it was before the put-back.</summary>
    public IReadOnlyList<string> Before { get; }

    /// <summary>Gets every save as it is once the backup's are all back.</summary>
    public IReadOnlyList<string> After { get; }

    public string Backup { get; }

    public bool IsUnfinished => File.Exists(Path.Combine(BackupsFolder, "put-back.json"));

    /// <summary>Gets a value indicating whether History leaves the put-back out, as it was taken back.</summary>
    public bool IsUndone => Directory.EnumerateFiles(BackupsFolder, "*-before.zip.undone").Any();

    public string Characters => Path.Combine(_folders.Documents, "Characters");

    private string BackupsFolder => Path.Combine(_folders.AppData, "save-backups", Profile);

    public string AppData => _folders.AppData;

    public Task<KilledRun> PutBackAsync(int killAt) => ChildCli.RunAsync(_folders.AppData, killAt, ["saves", "put-back", Backup, "-p", Profile, "--yes"]);

    public Task<KilledRun> RecoverAsync(int killAt, bool finish) => ChildCli.RunAsync(_folders.AppData, killAt, Recovery(finish));

    public CliOutcome PutBack() => InProcessCli.Run(_folders.AppData, ["saves", "put-back", Backup, "-p", Profile, "--yes"]);

    public CliOutcome Recover(bool finish) => InProcessCli.Run(_folders.AppData, Recovery(finish));

    public CliOutcome Run(string[] command) => InProcessCli.Run(_folders.AppData, command);

    public IReadOnlyList<string> State() => FolderState.FilesIn(Characters);

    /// <summary>Everything half written, in the saves folder and beside the backups.</summary>
    public IReadOnlyList<string> Leftovers() =>
        [.. new[] { Characters, BackupsFolder }.SelectMany(folder => Directory.EnumerateFiles(folder, "*.tmp", SearchOption.AllDirectories))];

    public void Dispose() => _folders.Dispose();

    private static string[] Recovery(bool finish) => ["saves", "recover", "-p", Profile, finish ? "--finish" : "--rollback"];

    private void Write(string save, int seed, int length)
    {
        var path = Path.Combine(Characters, save.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!); // A save is in a folder.
        File.WriteAllBytes(path, GateFixtures.Content(seed, length));
    }
}
