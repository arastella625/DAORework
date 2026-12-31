using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using DAORework.App.Composition;
using DAORework.App.Services;
using DAORework.App.Tests.Fakes;
using DAORework.Application;
using DAORework.Application.Abstractions;
using DAORework.Application.Diagnostics.Rules;
using DAORework.Core.Common;
using DAORework.Infrastructure;
using DAORework.Infrastructure.Mods;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DAORework.App.Tests;

/// <summary>
/// The real composition with the machine ports swapped for fakes: an in-memory file system for the game and mod
/// folders, fake known folders, a fake process launcher, a fake antivirus and a scripted path picker. Profiles and
/// reports still go through the real JSON adapters into a temp directory.
/// </summary>
internal sealed class AppTestHost : IDisposable
{
    private readonly string _appData = Path.Combine(Path.GetTempPath(), "DAORework.Tests", Guid.NewGuid().ToString("N"));
    private readonly ServiceProvider _services;

    /// <param name="replace">Puts a test's own services in, such as a store that holds its first save.</param>
    public AppTestHost(Action<IServiceCollection>? replace = null)
    {
        RecycleBin = new FakeRecycleBin(FileSystem);
        var services = new ServiceCollection()
            .AddLogging()
            .AddApplication()
            .AddInfrastructure(options => options.AppDataDirectory = _appData)
            .AddAppViewModels();
        services.Replace(ServiceDescriptor.Singleton<IFileSystem>(FileSystem));
        services.Replace(ServiceDescriptor.Singleton<IKnownFolders>(KnownFolders));
        services.Replace(ServiceDescriptor.Singleton<IProcessLauncher>(ProcessLauncher));
        services.Replace(ServiceDescriptor.Singleton<IUriLauncher>(UriLauncher));
        services.Replace(ServiceDescriptor.Singleton<IPathPicker>(Picker));
        services.Replace(ServiceDescriptor.Singleton<IClipboardText>(Clipboard));
        services.Replace(ServiceDescriptor.Singleton<IRegistry>(new EmptyRegistry()));
        services.Replace(ServiceDescriptor.Singleton<IHostPlatform>(new WindowsHost()));
        services.Replace(ServiceDescriptor.Singleton<ISystemAnimations>(Animations));
        services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));
        services.Replace(ServiceDescriptor.Singleton<IMalwareScanner>(Scanner));
        services.Replace(ServiceDescriptor.Singleton<IRecycleBin>(RecycleBin));
        services.Replace(ServiceDescriptor.Singleton<IGameProcesses>(Game));
        services.Replace(ServiceDescriptor.Singleton<IDiskSpace>(new RoomyDisk()));
        services.Replace(ServiceDescriptor.Singleton(sp => new SharedLibraryReading(LibraryReads = new CountingModLibrary(sp.GetRequiredService<FolderModLibrary>()))));
        replace?.Invoke(services);
        _services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }

    /// <summary>Gets a Steam library on a second drive, the case the well-known folders never covered.</summary>
    public static string SteamLibrary { get; } = MockUnixSupport.Path(@"D:\SteamLibrary");

    public static string InstallDirectory { get; } = Path.Combine(SteamLibrary, "steamapps", "common", "Dragon Age Ultimate Edition");

    public FakeRecycleBin RecycleBin { get; }

    /// <summary>Gets how many times the Library was read in full, once anything has asked for it.</summary>
    public CountingModLibrary? LibraryReads { get; private set; }

    public WatchedFileSystem FileSystem { get; } = new();

    public FakeKnownFolders KnownFolders { get; } = new();

    public FakeProcessLauncher ProcessLauncher { get; } = new();

    public FakeUriLauncher UriLauncher { get; } = new();

    public FakePathPicker Picker { get; } = new();

    public FakeClipboardText Clipboard { get; } = new();

    public FakeMalwareScanner Scanner { get; } = new();

    /// <summary>Gets the system's animations, off unless a test turns them on, so a screenshot is always the still.</summary>
    public FakeSystemAnimations Animations { get; } = new();

    /// <summary>Gets the clock, the system's unless a test moves it on.</summary>
    public ShiftedClock Clock { get; } = new();

    /// <summary>Gets the game, closed unless a test opens it: never this machine's own.</summary>
    public FakeGameProcesses Game { get; } = new();

    public string ProfilesDirectory => Path.Combine(_appData, "profiles");

    public string PreferencesFile => Path.Combine(_appData, "preferences.json");

    public string LibraryDirectory => Path.Combine(_appData, "library");

    public string LooksDirectory => Path.Combine(_appData, "looks");

    /// <summary>Gets the file that says DirectX 9 is installed.</summary>
    public string DirectX => Path.Combine(KnownFolders.SystemX86, PrerequisitesRule.DirectXProbeDll);

    public T Resolve<T>()
        where T : notnull
        => _services.GetRequiredService<T>();

    /// <summary>A complete install, with the runtimes it needs, and a documents folder with a few mod files, so screens have something to show.</summary>
    public void SeedRealisticInstall()
    {
        FileSystem.AddFile(GamePaths.GameExecutable(InstallDirectory), new MockFileData([0x4D, 0x5A]));
        FileSystem.AddFile(GamePaths.LauncherExecutable(InstallDirectory), new MockFileData([0x4D, 0x5A]));

        FileSystem.AddFile(DirectX, new MockFileData([0x4D, 0x5A]));
        FileSystem.Directory.CreateDirectory(Path.Combine(KnownFolders.Windows, "WinSxS", PrerequisitesRule.VcRedistSxsPrefix + "made-up"));

        // Steam under Program Files (x86) with a library list that names the second drive.
        var steam = Path.Combine(KnownFolders.ProgramFilesX86, "Steam");
        var libraries = $"\"libraryfolders\" {{ \"0\" {{ \"path\" \"{steam.Replace(@"\", @"\\")}\" }} \"1\" {{ \"path\" \"{SteamLibrary.Replace(@"\", @"\\")}\" }} }}";
        FileSystem.AddFile(Path.Combine(steam, "steamapps", "libraryfolders.vdf"), new MockFileData(libraries));
        FileSystem.AddFile(Path.Combine(SteamLibrary, "steamapps", "appmanifest_47810.acf"), new MockFileData("\"AppState\" { \"appid\" \"47810\" \"installdir\" \"Dragon Age Ultimate Edition\" }"));

        var documents = GamePaths.DefaultDocumentsDirectory(KnownFolders.MyDocuments);
        FileSystem.AddFile(Path.Combine(GamePaths.OverrideDirectory(documents), "qwinn_fixpack", "fixes.gda"), new MockFileData(new byte[2048]));
        FileSystem.AddFile(Path.Combine(GamePaths.OverrideDirectory(documents), "textures", "hair_01.dds"), new MockFileData(new byte[65536]));
        FileSystem.AddFile(Path.Combine(GamePaths.OverrideDirectory(documents), "dupe.gda"), new MockFileData(new byte[10]));
        FileSystem.AddFile(Path.Combine(GamePaths.OverrideDirectory(documents), "other", "dupe.gda"), new MockFileData(new byte[10]));
        FileSystem.AddFile(Path.Combine(GamePaths.AddInsDirectory(documents), "dao_prc_ep_1", "manifest.xml"), new MockFileData(new byte[512]));
        FileSystem.AddFile(Path.Combine(GamePaths.CharactersDirectory(documents), "Aeducan", "Saves", "Slot_1", "Slot_1.das"), new MockFileData(new byte[40960]));
        FileSystem.AddFile(Path.Combine(GamePaths.CharactersDirectory(documents), "Aeducan", "Saves", "Slot_1", "screen.dds"), new MockFileData(new byte[8192]));
    }

    public void Dispose()
    {
        _services.Dispose();
        if (Directory.Exists(_appData))
        {
            Directory.Delete(_appData, recursive: true);
        }
    }

    /// <summary>The tests run on Windows and on Linux CI; their made-up installs are Windows ones.</summary>
    private sealed class WindowsHost : IHostPlatform
    {
        public bool IsLinux => false;
    }
}
