using System.IO.Abstractions.TestingHelpers;
using System.IO.Compression;
using System.Text;
using DAORework.Application.Common;
using DAORework.Core.Diagnostics;
using DAORework.Infrastructure.Mods;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DAORework.Infrastructure.Tests.Mods;

/// <summary>A <c>.dazip</c> wrapped in a download is opened from a temporary file, within limits (PR #237).</summary>
public sealed class WrappedDazipImportTests
{
    private const string Manifest = "<Manifest Type=\"AddIn\"><AddInsList><AddInItem UID=\"Extra_Dog_Slot\" Name=\"Extra Dog Slot\" /></AddInsList></Manifest>";

    private static readonly string _appData = MockUnixSupport.Path(@"C:\AppData\DAORework");
    private static readonly string _downloads = MockUnixSupport.Path(@"C:\Users\Me\Downloads");
    private static readonly string _temp = Path.Combine(_appData, "library", ".import-temp");
    private static readonly DateTimeOffset _entryTime = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly MockFileSystem _fileSystem = new();
    private readonly FolderModLibrary _library;

    public WrappedDazipImportTests()
    {
        _library = new FolderModLibrary(_fileSystem, Options.Create(new DaoReworkOptions { AppDataDirectory = _appData }), new FakeTimeProvider(new DateTimeOffset(2026, 9, 30, 12, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public async Task ThreeLayersAreOpened_AndAFourthIsRefused_LeavingNoTemporaryFiles()
    {
        var three = await _library.ImportAsync(Download("three.zip", Wrapped(layers: 3)));
        var four = await _library.ImportAsync(Download("four.zip", Wrapped(layers: 4)));

        Assert.Equal("Extra Dog Slot", three.Value.Entry.Mod.Name);
        Assert.False(four.IsSuccess);
        Assert.Equal(DiagnosticCodes.ModImportInvalid, four.Error!.Code);
        Assert.Empty(TemporaryFiles());
    }

    [Fact]
    public async Task ADamagedDazipInside_IsNotImported_AndLeavesNoTemporaryFile()
    {
        var damaged = await _library.ImportAsync(Download("damaged.zip", Zip(("dog.dazip", "not a zip"u8.ToArray()))));

        Assert.False(damaged.IsSuccess);
        Assert.Empty(TemporaryFiles());
        Assert.Empty(await _library.ListAsync());
    }

    [Fact]
    public async Task AFileLeftByAKilledImport_IsClearedByTheNextImport()
    {
        _fileSystem.AddFile(Path.Combine(_temp, "left-behind.tmp"), new MockFileData("half a dazip"));

        await _library.ImportAsync(Download("dog.dazip", Dazip()));

        Assert.Empty(TemporaryFiles());
    }

    [Theory]
    [InlineData(10, true, 10)]
    [InlineData(9, false, 0)]
    public async Task Copy_StopsAtTheLimit_WithoutWritingPastIt(long limit, bool fits, long written)
    {
        using var destination = new MemoryStream();

        var copied = await BoundedStreamCopy.CopyAsync(new MemoryStream(new byte[10]), destination, limit, CancellationToken.None);

        Assert.Equal(fits, copied);
        Assert.Equal(written, destination.Length);
    }

    private string[] TemporaryFiles() => _fileSystem.Directory.Exists(_temp) ? _fileSystem.Directory.GetFiles(_temp) : [];

    /// <summary>A download holding a <c>.dazip</c> that holds another, <paramref name="layers"/> deep before the mod's own.</summary>
    private static byte[] Wrapped(int layers)
    {
        var bytes = Dazip();
        for (var layer = layers; layer > 0; layer--)
        {
            bytes = Zip(($"layer{layer}.dazip", bytes));
        }

        return bytes;
    }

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
}
