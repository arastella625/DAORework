using System.IO.Abstractions.TestingHelpers;
using System.Text.Json.Nodes;
using DAORework.Application.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Troubleshooting;
using DAORework.Infrastructure.Mods;
using DAORework.Infrastructure.Tests.Fakes;
using Microsoft.Extensions.Options;
using Xunit;

namespace DAORework.Infrastructure.Tests.Mods;

public sealed class JsonProblemSearchStoreTests
{
    private const string Documents = "/docs/BioWare/Dragon Age";

    private readonly MockFileSystem _fileSystem = new();
    private readonly DaoReworkOptions _options = new() { AppDataDirectory = "/appdata" };
    private readonly JsonProblemSearchStore _store;

    public JsonProblemSearchStoreTests()
    {
        _store = new JsonProblemSearchStore(_fileSystem, Options.Create(_options), RecordKeys.Over(_fileSystem, Options.Create(_options)));
    }

    [Fact]
    public async Task Load_NothingSaved_IsNoSearch() => Assert.Null((await _store.LoadAsync(Documents)).Value);

    [Fact]
    public async Task Save_ThenLoad_GivesTheSameRoundBack()
    {
        var search = ProblemSearch.Start(["a", "b", "c", "d"]).Answer(stillHappens: false);

        await _store.SaveAsync(Documents, search);
        var loaded = (await _store.LoadAsync(Documents)).Value!;

        Assert.Equal(search.Original, loaded.Original);
        Assert.Equal(search.Suspects, loaded.Suspects);
        Assert.Equal(search.Off, loaded.Off);
        Assert.Equal(2, loaded.Round);
        Assert.True(loaded.Proven);
    }

    [Fact]
    public async Task Save_ThenLoad_KeepsWhatWasLeftOn()
    {
        await _store.SaveAsync(Documents, ProblemSearch.Start(["a", "b", "looks"], ["looks"]));

        Assert.Equal(["looks"], (await _store.LoadAsync(Documents)).Value!.LeftOn);
    }

    [Theory]
    [InlineData(1, "None", "looks")] // Every mod it tests is still a suspect, so the rest was left on.
    [InlineData(2, "None", "")] // A mod ruled out looks the same as one left on, so neither is said.
    [InlineData(1, "Found", "")]
    public async Task Load_ASearchFromVersion1_GetsWhatItLeftOn_WhileThatCanBeTold(int round, string end, string leftOn)
    {
        await WriteAsync(document =>
        {
            document.Remove("leftOn");
            (document["schemaVersion"], document["round"], document["end"]) = (1, round, end);
        });

        var loaded = (await _store.LoadAsync(Documents)).Value!;

        Assert.Equal(leftOn, string.Join(",", loaded.LeftOn));
        Assert.Equal(ProblemSearch.CurrentSchemaVersion, loaded.SchemaVersion);
    }

    [Theory]
    [InlineData("leftOn")]
    [InlineData("original")]
    [InlineData("off")]
    public async Task Load_AListWrittenAsNull_SaysItCantBeRead_AndHowToGetPastIt(string list)
    {
        await WriteAsync(document => document[list] = null);

        var loaded = await _store.LoadAsync(Documents);

        Assert.Equal(DiagnosticCodes.ModSearchUnreadable, loaded.Error!.Code);
        Assert.Equal("Start a new search to replace it.", loaded.Error.Recommendation);
    }

    [Fact]
    public async Task Save_AFinishedSearch_KeepsHowItEnded()
    {
        var search = ProblemSearch.Start(["only"]).Answer(stillHappens: false);

        await _store.SaveAsync(Documents, search);
        var loaded = (await _store.LoadAsync(Documents)).Value!;

        Assert.Equal(ProblemSearchEnd.Found, loaded.End);
        Assert.Equal("only", loaded.Culprit);
    }

    [Fact]
    public async Task Delete_ThenLoad_IsNoSearch()
    {
        await _store.SaveAsync(Documents, ProblemSearch.Start(["a", "b"]));

        _store.Delete(Documents);

        Assert.Null((await _store.LoadAsync(Documents)).Value);
    }

    [Fact]
    public void Delete_NothingEverSaved_DoesNothing() => _store.Delete(Documents);

    [Fact]
    public async Task Load_ABrokenFile_SaysSo_AndHowToGetPastIt()
    {
        await _store.SaveAsync(Documents, ProblemSearch.Start(["a", "b"]));
        var path = _fileSystem.Directory.GetFiles(_options.ProblemSearchesDirectory).Single();
        await _fileSystem.File.WriteAllTextAsync(path, "not json");

        var result = await _store.LoadAsync(Documents);

        Assert.Equal(DiagnosticCodes.ModSearchUnreadable, result.Error!.Code);
    }

    // A search as saved, then changed as an older build or a hand would leave it.
    private async Task WriteAsync(Action<JsonObject> change)
    {
        await _store.SaveAsync(Documents, ProblemSearch.Start(["a", "b", "looks"], ["looks"]));
        var file = _fileSystem.Directory.GetFiles(_options.ProblemSearchesDirectory).Single();
        var document = JsonNode.Parse(_fileSystem.File.ReadAllText(file))!.AsObject(); // Just saved, so never empty.
        change(document);
        _fileSystem.File.WriteAllText(file, document.ToJsonString());
    }
}
