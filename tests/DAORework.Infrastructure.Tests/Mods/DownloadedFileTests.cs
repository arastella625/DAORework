using System.IO.Abstractions.TestingHelpers;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using DAORework.Application.Common;
using DAORework.Core.Mods.Library;
using DAORework.Infrastructure.Mods;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DAORework.Infrastructure.Tests.Mods;

/// <summary>The download a mod was added from, saved in its <c>mod.json</c> (schema 5, ADR-0074 §5).</summary>
public sealed class DownloadedFileTests
{
    private static readonly string _appData = MockUnixSupport.Path(@"C:\AppData\DAORework");
    private static readonly byte[] _dazip = Zip(("Manifest.xml", """<Manifest><AddInsList><AddInItem UID="Dog" Name="Dog Slot" /></AddInsList></Manifest>"""u8.ToArray()), ("Contents/addins/Dog/dog.gda", "dog"u8.ToArray()));

    private readonly MockFileSystem _fileSystem = new();
    private readonly FolderModLibrary _library;

    public DownloadedFileTests()
    {
        _library = new FolderModLibrary(_fileSystem, Options.Create(new DaoReworkOptions { AppDataDirectory = _appData }), new FakeTimeProvider());
    }

    [Fact]
    public async Task Import_Zip_SavesItsNameMd5AndSize()
    {
        var zip = Zip(("hair.dds", "hair"u8.ToArray()));

        var entry = await ImportAsync("Better Hair-1234-1-0-1600000000.zip", zip);

        Assert.Equal(Expected("Better Hair-1234-1-0-1600000000.zip", zip), entry.Download);
        Assert.Equal(entry.Download, Assert.Single(await _library.ListAsync()).Download);
    }

    [Fact]
    public async Task Import_DazipInsideAZip_SavesTheOuterZip_WhichIsTheFileNexusHolds()
    {
        var outer = Zip(("dog.dazip", _dazip));

        var entry = await ImportAsync("Dog-664-1-41.zip", outer);

        Assert.Equal(Expected("Dog-664-1-41.zip", outer), entry.Download);
        Assert.Equal("dog.dazip", entry.SourceName); // What identifies the mod is unchanged.
    }

    [Fact]
    public async Task Import_ModAddedBeforeThis_GetsItsDownloadWhenAddedAgain()
    {
        var zip = Zip(("hair.dds", "hair"u8.ToArray()));
        var before = await ImportAsync("Hair.zip", zip);
        var metadata = Path.Combine(_appData, "library", before.Mod.Id + ".mod.json");
        var json = JsonNode.Parse(_fileSystem.File.ReadAllText(metadata))!.AsObject();
        json.Remove("download");
        json["schemaVersion"] = 4;
        _fileSystem.File.WriteAllText(metadata, json.ToJsonString());
        var listed = Assert.Single(await _library.ListAsync());

        var again = await ImportAsync("Hair-1234-1-0.zip", zip);

        Assert.Null(listed.Download);
        Assert.Equal(Expected("Hair-1234-1-0.zip", zip), again.Download);
        Assert.Equal(before with { Download = null }, again with { Download = null, Mod = before.Mod, Pictures = before.Pictures }); // Nothing else changed.
        Assert.Equal(again.Download, Assert.Single(await _library.ListAsync()).Download);
    }

    [Fact]
    public async Task Import_ThePagesZipAfterItsBareDazip_TakesItsPlace()
    {
        var outer = Zip(("dog.dazip", _dazip));
        await ImportAsync("dog.dazip", _dazip);

        var again = await ImportAsync("Dog-664-1-41.zip", outer);

        Assert.Equal(Expected("Dog-664-1-41.zip", outer), again.Download);
        Assert.Single(await _library.ListAsync());
    }

    [Fact]
    public async Task Import_Folder_HasNoDownload()
    {
        var folder = MockUnixSupport.Path(@"C:\Users\Me\Downloads\Hair");
        _fileSystem.AddFile(Path.Combine(folder, "hair.dds"), new MockFileData("hair"));

        var entry = (await _library.ImportAsync(folder)).Value.Entry;

        Assert.Null(entry.Download);
    }

    private static DownloadedFile Expected(string name, byte[] bytes)
    {
        using var md5 = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
        md5.AppendData(bytes);
        return new DownloadedFile(name, Convert.ToHexStringLower(md5.GetHashAndReset()), bytes.Length);
    }

    private static byte[] Zip(params (string Name, byte[] Content)[] entries)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                using var stream = zip.CreateEntry(name).Open();
                stream.Write(content);
            }
        }

        return buffer.ToArray();
    }

    private async Task<LibraryEntry> ImportAsync(string name, byte[] bytes)
    {
        var path = MockUnixSupport.Path($@"C:\Users\Me\Downloads\{name}");
        _fileSystem.AddFile(path, new MockFileData(bytes));
        return (await _library.ImportAsync(path)).Value.Entry;
    }
}
