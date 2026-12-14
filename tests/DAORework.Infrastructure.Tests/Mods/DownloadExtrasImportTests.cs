using System.IO.Abstractions.TestingHelpers;
using System.IO.Compression;
using System.Text;
using DAORework.Application.Abstractions;
using DAORework.Application.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Safety;
using DAORework.Infrastructure.Mods;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DAORework.Infrastructure.Tests.Mods;

/// <summary>A download's readmes and pictures beside the <c>.dazip</c> it wraps are kept for the mod's page (ADR-0049 §2).</summary>
public sealed class DownloadExtrasImportTests
{
    private const string Manifest = "<Manifest Type=\"AddIn\"><AddInsList><AddInItem UID=\"Extra_Dog_Slot\" Name=\"Extra Dog Slot\" /></AddInsList></Manifest>";

    private static readonly string _appData = MockUnixSupport.Path(@"C:\AppData\DAORework");
    private static readonly string _downloads = MockUnixSupport.Path(@"C:\Users\Me\Downloads");
    private static readonly DateTimeOffset _entryTime = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly MockFileSystem _fileSystem = new();

    [Fact]
    public async Task ANexusZip_KeepsItsReadmeAndPictures_ForThePageOnly()
    {
        var download = Download("Extra Dog Slot-123.zip", Zip(
            ("dog.dazip", Dazip()),
            ("Read Me.txt", "# Extra Dog Slot\n\nLets the dog come along in every camp.\n\nInstall with DAORework."u8.ToArray()),
            ("images/camp.png", "png"u8.ToArray()),
            ("setup.exe", "MZ"u8.ToArray()),
            ("textures/dog.dds", "dds"u8.ToArray())));

        var entry = (await Library().ImportAsync(download)).Value.Entry;

        Assert.Equal(["download/images/camp.png"], entry.Pictures);
        Assert.Equal("Lets the dog come along in every camp.", entry.Description);
        Assert.DoesNotContain(entry.Mod.Files, f => f.RelativePath.StartsWith("download/", StringComparison.Ordinal));
        Assert.Equal(["Read Me.txt", "images"], Kept(entry.Mod.Id).Order(StringComparer.Ordinal));
        Assert.True(_fileSystem.File.Exists(ModPath(entry.Mod.Id, "download", "images", "camp.png")));
    }

    [Fact]
    public async Task TheModsOwnWordsAndPictures_ComeFirst_AndAnExtraNeverLandsOnTheModsFile()
    {
        var dazip = Zip(
            ("Manifest.xml", Encoding.UTF8.GetBytes(Manifest.Replace(" />", "><Description DefaultText=\"From the manifest.\" /></AddInItem>", StringComparison.Ordinal))),
            ("Contents/addins/Extra_Dog_Slot/dog.gda", "dog"u8.ToArray()),
            ("preview.png", "own"u8.ToArray()),
            ("download/shot.png", "the mod's own"u8.ToArray()));
        var download = Download("dog.zip", Zip(("dog.dazip", dazip), ("readme.md", "From the readme."u8.ToArray()), ("shot.png", "the download's"u8.ToArray())));

        var entry = (await Library().ImportAsync(download)).Value.Entry;

        Assert.Equal("From the manifest.", entry.Description);
        Assert.Equal(["download/shot.png", "preview.png"], entry.Pictures); // The download's shot.png would land on the mod's own.
        Assert.Equal("the mod's own", _fileSystem.File.ReadAllText(ModPath(entry.Mod.Id, "download", "shot.png")));
    }

    [Fact]
    public async Task TheExtras_OfTheOutermostDownload_AreKept_WhenTheDazipIsWrappedTwice()
    {
        var download = Download("dog.zip", Zip(("inner.zip.dazip", Zip(("dog.dazip", Dazip()), ("inner.png", "inner"u8.ToArray()))), ("outer.png", "outer"u8.ToArray())));

        var entry = (await Library().ImportAsync(download)).Value.Entry;

        Assert.Equal(["download/outer.png"], entry.Pictures);
    }

    [Fact]
    public async Task TheExtras_AreScannedWithTheMod_AndNothingIsKeptWhenAThreatIsFound()
    {
        var scanner = new RecordingScanner(new MalwareScan(MalwareScanStatus.ThreatFound, "readme.txt was reported by the test scanner."));
        var download = Download("dog.zip", Zip(("dog.dazip", Dazip()), ("readme.txt", "hello"u8.ToArray())));

        var result = await Library(scanner).ImportAsync(download);

        Assert.Equal(DiagnosticCodes.ModSafetyThreatFound, result.Error!.Code);
        Assert.Contains("download/readme.txt", scanner.Scanned);
        Assert.DoesNotContain(_fileSystem.Directory.GetDirectories(Path.Combine(_appData, "library")), d => !d.EndsWith(".import-temp", StringComparison.Ordinal));
    }

    private FolderModLibrary Library(IMalwareScanner? scanner = null) =>
        new(_fileSystem, Options.Create(new DaoReworkOptions { AppDataDirectory = _appData }), new FakeTimeProvider(new DateTimeOffset(2026, 9, 30, 12, 0, 0, TimeSpan.Zero)), scanner);

    private string ModPath(string id, params string[] parts) => Path.Combine([_appData, "library", id, .. parts]);

    private IEnumerable<string> Kept(string id) =>
        _fileSystem.Directory.EnumerateFileSystemEntries(ModPath(id, "download")).Select(Path.GetFileName)!;

    private static byte[] Dazip() => Zip(("Manifest.xml", Encoding.UTF8.GetBytes(Manifest)), ("Contents/addins/Extra_Dog_Slot/dog.gda", "dog"u8.ToArray()));

    private static byte[] Zip(params (string Name, byte[] Content)[] entries)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                var entry = zip.CreateEntry(name);
                entry.LastWriteTime = _entryTime;
                using var stream = entry.Open();
                stream.Write(content);
            }
        }

        return buffer.ToArray();
    }

    private string Download(string name, byte[] content)
    {
        var path = Path.Combine(_downloads, name);
        _fileSystem.AddFile(path, new MockFileData(content));
        return path;
    }

    private sealed class RecordingScanner(MalwareScan verdict) : IMalwareScanner
    {
        public List<string> Scanned { get; } = [];

        public Task<MalwareScan> ScanAsync(IReadOnlyList<ScanTarget> files, CancellationToken cancellationToken = default)
        {
            Scanned.AddRange(files.Select(f => f.Name));
            return Task.FromResult(verdict);
        }
    }
}
