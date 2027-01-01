using System.IO.Abstractions.TestingHelpers;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using DAORework.Application.Common;
using DAORework.Core.Mods.Library;
using DAORework.Infrastructure.Mods;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DAORework.Infrastructure.Tests.Mods;

/// <summary>Filling in an older Library mod's words and pictures (ADR-0049 §6) never stops the Library listing, and reads only inside the mod.</summary>
public sealed class LibraryWordsTests
{
    private static readonly string _appData = MockUnixSupport.Path(@"C:\AppData\DAORework");
    private static readonly string _download = MockUnixSupport.Path(@"C:\Users\Me\Downloads\Older.zip");

    private readonly MockFileSystem _fileSystem = new();
    private readonly FolderModLibrary _library;

    public LibraryWordsTests()
    {
        _library = new FolderModLibrary(_fileSystem, Options.Create(new DaoReworkOptions { AppDataDirectory = _appData }), new FakeTimeProvider());
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, text) in new[] { ("eyes.dds", "DDS"), ("readme.txt", "Brighter eyes.") })
            {
                using var stream = zip.CreateEntry(name).Open();
                stream.Write(Encoding.UTF8.GetBytes(text));
            }
        }

        _fileSystem.AddFile(_download, new MockFileData(buffer.ToArray()));
    }

    [Fact]
    public async Task List_AnOlderModWhoseModJsonCantBeSaved_StillListsWithItsWords()
    {
        var entry = await ImportAsVersionThreeAsync();
        _fileSystem.File.SetAttributes(MetadataPath(entry), FileAttributes.ReadOnly);

        var listed = Assert.Single(await _library.ListAsync());

        Assert.Equal("Brighter eyes.", listed.Description);
        Assert.Equal(3, JsonNode.Parse(_fileSystem.File.ReadAllText(MetadataPath(entry)))!["schemaVersion"]!.GetValue<int>()); // Tried again next time.
    }

    [Fact]
    public async Task List_AModJsonEditedToPointOutside_ReadsNothingThere()
    {
        var entry = await ImportAsVersionThreeAsync(json =>
        {
            var files = json["mod"]!["files"]!.AsArray();
            var readme = files.Single(f => f!["relativePath"]!.GetValue<string>() == "readme.txt")!;
            readme["relativePath"] = "../Other/readme.txt";
        });
        _fileSystem.AddFile(Path.Combine(_appData, "library", "Other", "readme.txt"), new MockFileData("Another mod's words."));

        var listed = Assert.Single(await _library.ListAsync());

        Assert.Null(listed.Description);
    }

    [Theory]
    [InlineData("INSTALLATION: Place all the textures into your override folder.", "Brighter eyes.")]
    [InlineData("Words of its own.", "Words of its own.")]
    public async Task List_AnInstallNoteSavedAsTheDescription_IsFoundAgain_AndNothingElseIs(string saved, string expected)
    {
        var entry = (await _library.ImportAsync(_download, cancellationToken: CancellationToken.None)).Value.Entry;
        var json = JsonNode.Parse(_fileSystem.File.ReadAllText(MetadataPath(entry)))!.AsObject();
        json["description"] = saved;
        _fileSystem.File.WriteAllText(MetadataPath(entry), json.ToJsonString());

        Assert.Equal(expected, Assert.Single(await _library.ListAsync()).Description);
    }

    private async Task<LibraryEntry> ImportAsVersionThreeAsync(Action<JsonObject>? change = null)
    {
        var entry = (await _library.ImportAsync(_download, cancellationToken: CancellationToken.None)).Value.Entry;
        var json = JsonNode.Parse(_fileSystem.File.ReadAllText(MetadataPath(entry)))!.AsObject();
        json["schemaVersion"] = 3;
        json.Remove("description");
        json.Remove("author");
        json.Remove("pictures");
        change?.Invoke(json);
        _fileSystem.File.WriteAllText(MetadataPath(entry), json.ToJsonString());
        return entry;
    }

    private static string MetadataPath(LibraryEntry entry) => Path.Combine(_appData, "library", entry.Mod.Id + ".mod.json");
}
