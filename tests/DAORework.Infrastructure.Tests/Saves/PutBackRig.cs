using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using System.IO.Compression;
using DAORework.Application;
using DAORework.Application.Abstractions;
using DAORework.Application.Profiles;
using DAORework.Application.Saves;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Apply;
using DAORework.Core.Profiles;
using DAORework.Core.Saves;
using DAORework.Infrastructure.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DAORework.Infrastructure.Tests.Saves;

/// <summary>Everything a put-back uses, for real, on a made-up disk: only the game, the free space and the clock are the test's.</summary>
internal sealed class PutBackRig : IDisposable
{
    public const string Profile = "Lyras";
    public const string Quick = "Lyra/Saves/QuickSave/QuickSave.das";
    public const string Slot1 = "Lyra/Saves/Slot_1/Slot_1.das";
    public const string Slot2 = "Lyra/Saves/Slot_2/Slot_2.das";
    public const string Slot9 = "Lyra/Saves/Slot_9/Slot_9.das";

    private static readonly string _documents = MockUnixSupport.Path(@"D:\BioWare\Dragon Age");

    private readonly ServiceProvider _services;

    /// <param name="more">Replaces some of it, for a test that needs its own.</param>
    public PutBackRig(Action<IServiceCollection>? more = null)
    {
        FileSystem.MockTime(() => Clock.GetUtcNow().UtcDateTime);
        var services = new ServiceCollection()
            .AddLogging()
            .AddApplication()
            .AddInfrastructure(options => options.AppDataDirectory = MockUnixSupport.Path(@"C:\AppData\DAORework"));
        services.Replace(ServiceDescriptor.Singleton<IFileSystem>(FileSystem));
        services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));
        services.Replace(ServiceDescriptor.Singleton<IKnownFolders>(new FakeKnownFolders()));
        services.Replace(ServiceDescriptor.Singleton<IGameProcesses>(Game));
        services.Replace(ServiceDescriptor.Singleton<IDiskSpace>(Space));
        services.Replace(ServiceDescriptor.Singleton<ISavesFolderLock>(Lock));
        more?.Invoke(services);
        _services = services.BuildServiceProvider();
        SaveProfile(_documents);
    }

    public static string Characters { get; } = GamePaths.CharactersDirectory(_documents);

    public MockFileSystem FileSystem { get; } = new();

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 9, 1, 18, 0, 0, TimeSpan.Zero));

    public FakeGameProcesses Game { get; } = new();

    public FakeDiskSpace Space { get; } = new();

    /// <summary>Gets the lock on the saves folder: the made-up disk lets a file be opened twice, so it can't be the real one.</summary>
    public FakeSavesFolderLock Lock { get; } = new();

    public string BackupsFolder => Get<ISaveBackupStore>().FolderOf(Profile);

    /// <summary>Gets every file in the saves folder with what's in it, by its place there.</summary>
    public IReadOnlyDictionary<string, string> Saves => FileSystem.AllFiles
        .Where(path => path.StartsWith(Characters, StringComparison.OrdinalIgnoreCase))
        .ToDictionary(path => Path.GetRelativePath(Characters, path).Replace('\\', '/'), path => FileSystem.File.ReadAllText(path));

    public T Get<T>()
        where T : notnull => _services.GetRequiredService<T>();

    public void SaveProfile(string documents, string name = Profile) =>
        Get<IProfileRepository>().SaveAsync(new RuntimeProfile { Name = name, UserDocumentsDirectory = documents }).GetAwaiter().GetResult();

    /// <summary>The player saves: a minute later each time.</summary>
    public void Play(params (string Path, string Content)[] saves)
    {
        Clock.Advance(TimeSpan.FromMinutes(1));
        foreach (var (path, content) in saves)
        {
            FileSystem.AddFile(PathOf(path), new MockFileData(content) { LastWriteTime = Clock.GetUtcNow(), CreationTime = Clock.GetUtcNow() });
        }
    }

    public string PathOf(string save) => Path.Combine(Characters, save.Replace('/', Path.DirectorySeparatorChar));

    /// <summary><i>Back up now</i>; returns the backup's file name.</summary>
    public async Task<string> BackUpAsync()
    {
        Clock.Advance(TimeSpan.FromMinutes(1));
        return (await Get<BackupSaves>().ExecuteAsync(new BackupSavesRequest(Profile, SaveBackupRetention.DefaultKeepLatest))).Value.Backup.FileName;
    }

    /// <summary>A zip a player dropped into the folder of backups; returns its file name.</summary>
    public string DropZip(params (string Name, string Content)[] entries)
    {
        using var bytes = new MemoryStream();
        using (var zip = new ZipArchive(bytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                using var writer = new StreamWriter(zip.CreateEntry(name).Open());
                writer.Write(content);
            }
        }

        return DropFile(bytes.ToArray());
    }

    public string DropFile(byte[] content)
    {
        const string Name = "20260801-120000-000-abcd.zip";
        FileSystem.AddFile(Path.Combine(BackupsFolder, Name), new MockFileData(content));
        return Name;
    }

    public Task<Result<SavesPutBackPlan>> PlanAsync(string backup, bool isUndo = false) =>
        Get<PlanSavesPutBack>().ExecuteAsync(new PlanSavesPutBackRequest(Profile, backup, isUndo));

    public Task<Result<SavesPutBackPlan>> RunAsync(SavesPutBackPlan plan)
    {
        Clock.Advance(TimeSpan.FromMinutes(1));
        return Get<PutSavesBack>().ExecuteAsync(new PutSavesBackRequest(Profile, plan));
    }

    /// <summary>Previews it and agrees.</summary>
    public async Task<Result<SavesPutBackPlan>> PutBackAsync(string backup, bool isUndo = false) =>
        (await PlanAsync(backup, isUndo)) is { IsSuccess: true } planned ? await RunAsync(planned.Value) : await PlanAsync(backup, isUndo);

    /// <summary>Backs up three saves, then plays on: two are saved over, one is deleted and one is new. Returns the backup.</summary>
    public async Task<string> PlayedOnAsync()
    {
        Play((Quick, "quick 1"), (Slot1, "slot 1"), (Slot2, "slot 2"));
        var backup = await BackUpAsync();
        FileSystem.Directory.Delete(Path.GetDirectoryName(PathOf(Slot2))!, recursive: true); // A save is in a folder.
        Play((Quick, "quick 2"), (Slot1, "slot 1 b"), (Slot9, "slot 9"));
        return backup;
    }

    /// <summary>Plays on, then puts that backup back, stopped after this many of its three files by the game opening.</summary>
    public async Task<(string Backup, string Before)> StopAfterAsync(int files)
    {
        const int AsksBeforeTheFirstFile = 2; // At the click, and before the note.
        var backup = await PlayedOnAsync();
        var plan = (await PlanAsync(backup)).Value;
        Game.ClosedFor = AsksBeforeTheFirstFile + files;
        Assert.Equal(DiagnosticCodes.SavePutBackGameRunning, (await RunAsync(plan)).Error?.Code);
        Game.ClosedFor = null;
        return (backup, (await HistoryAsync()).Changes[0].BeforeFile);
    }

    public Task<Result<SavesPutBackPlan>> RecoverAsync(RecoveryChoice choice, string profile = Profile) =>
        Get<RecoverSavesPutBack>().ExecuteAsync(new RecoverSavesPutBackRequest(profile, choice));

    public Task<Result> KeepAsync(string profile = Profile) => Get<KeepSavesAsTheyAre>().ExecuteAsync(new KeepSavesAsTheyAreRequest(profile));

    public Task<Result<SaveBackupResult>> TryBackUpAsync(string profile = Profile) =>
        Get<BackupSaves>().ExecuteAsync(new BackupSavesRequest(profile, SaveBackupRetention.DefaultKeepLatest));

    public async Task<SavesPutBacks> HistoryAsync(string profile = Profile) => (await Get<ListSavesPutBacks>().ExecuteAsync(new ListSaveBackupsRequest(profile))).Value;

    public void Dispose() => _services.Dispose();
}
