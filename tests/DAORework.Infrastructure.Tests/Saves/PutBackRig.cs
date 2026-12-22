using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using System.IO.Compression;
using DAORework.Application;
using DAORework.Application.Abstractions;
using DAORework.Application.Profiles;
using DAORework.Application.Saves;
using DAORework.Core.Common;
using DAORework.Core.Mods.Apply;
using DAORework.Core.Profiles;
using DAORework.Core.Saves;
using DAORework.Infrastructure.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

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

    public PutBackRig()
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
        _services = services.BuildServiceProvider();
        SaveProfile(_documents);
    }

    public static string Characters { get; } = GamePaths.CharactersDirectory(_documents);

    public MockFileSystem FileSystem { get; } = new();

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 9, 1, 18, 0, 0, TimeSpan.Zero));

    public FakeGameProcesses Game { get; } = new();

    public FakeDiskSpace Space { get; } = new();

    public string BackupsFolder => Get<ISaveBackupStore>().FolderOf(Profile);

    /// <summary>Gets every file in the saves folder with what's in it, by its place there.</summary>
    public IReadOnlyDictionary<string, string> Saves => FileSystem.AllFiles
        .Where(path => path.StartsWith(Characters, StringComparison.OrdinalIgnoreCase))
        .ToDictionary(path => Path.GetRelativePath(Characters, path).Replace('\\', '/'), path => FileSystem.File.ReadAllText(path));

    public T Get<T>()
        where T : notnull => _services.GetRequiredService<T>();

    public void SaveProfile(string documents) =>
        Get<IProfileRepository>().SaveAsync(new RuntimeProfile { Name = Profile, UserDocumentsDirectory = documents }).GetAwaiter().GetResult();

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

    public Task<Result<SavesPutBackPlan>> RecoverAsync(RecoveryChoice choice) =>
        Get<RecoverSavesPutBack>().ExecuteAsync(new RecoverSavesPutBackRequest(Profile, choice));

    public async Task<SavesPutBacks> HistoryAsync() => (await Get<ListSavesPutBacks>().ExecuteAsync(new ListSaveBackupsRequest(Profile))).Value;

    public void Dispose() => _services.Dispose();
}
