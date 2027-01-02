using System.IO.Abstractions.TestingHelpers;
using DAORework.Application.Common;
using DAORework.Core.Mods.Backups;
using DAORework.Infrastructure.Mods;
using DAORework.Infrastructure.Tests.Fakes;
using Microsoft.Extensions.Options;
using Xunit;

namespace DAORework.Infrastructure.Tests.Mods;

/// <summary>One name for a folder and a link to it, and what older versions kept under the link's own name (ADR-0012, amended).</summary>
public sealed class FolderRecordKeysTests
{
    private const string NothingOn = "{\"activeModIds\":[],\"files\":[],\"addedAddIns\":[]}";

    private static readonly string _real = MockUnixSupport.Path(@"D:\BioWare\Dragon Age");
    private static readonly string _link = MockUnixSupport.Path(@"C:\Documents\Dragon Age");
    private static readonly string _realKey = DocumentsKey.For(_real);
    private static readonly string _linkKey = DocumentsKey.For(_link);

    private readonly MockFileSystem _files = new();
    private readonly DaoReworkOptions _options = new() { AppDataDirectory = MockUnixSupport.Path(@"C:\AppData\DAORework") };
    private readonly FolderRecordKeys _keys;

    public FolderRecordKeysTests()
    {
        _files.AddDirectory(_real);
        _files.AddDirectory(_files.Path.GetDirectoryName(_link)!);
        _files.Directory.CreateSymbolicLink(_link, _real);
        _keys = RecordKeys.Over(_files, Options.Create(_options));
    }

    [Fact]
    public void For_AFolderAndALinkToIt_IsOneName()
    {
        Assert.Equal(_realKey, _keys.For(_real));
        Assert.Equal(_realKey, _keys.For(_link));
    }

    [Fact]
    public void For_AFolderWithNoLink_KeepsTheNameItAlwaysHad()
    {
        var plain = MockUnixSupport.Path(@"C:\Elsewhere\Dragon Age");

        Assert.Equal(DocumentsKey.For(plain), _keys.For(plain));
    }

    [Fact]
    public void For_ALinkWithEverythingUnderItsOwnName_CarriesAllOfItOver()
    {
        Add(_options.DeploymentsDirectory, _linkKey + ".json", ModsOn("linked"));
        Add(_options.PlayHistoryDirectory, _linkKey + ".json", "games");
        Add(_options.ProblemSearchesDirectory, _linkKey + ".json", "search");
        Add(_options.VortexHandoversDirectory, _linkKey + ".json", "handover");
        Add(_options.VortexHandoversDirectory, _linkKey + ".AddIns.xml", "add-ins");
        Add(Path.Combine(_options.DeploymentBackupsDirectory, _linkKey, "b1"), "manifest.json", "backup");

        Assert.Equal(_realKey, _keys.For(_link));

        Assert.Equal(ModsOn("linked"), Read(_options.DeploymentsDirectory, _realKey + ".json"));
        Assert.Equal("games", Read(_options.PlayHistoryDirectory, _realKey + ".json"));
        Assert.Equal("search", Read(_options.ProblemSearchesDirectory, _realKey + ".json"));
        Assert.Equal("handover", Read(_options.VortexHandoversDirectory, _realKey + ".json"));
        Assert.Equal("add-ins", Read(_options.VortexHandoversDirectory, _realKey + ".AddIns.xml"));
        Assert.Equal("backup", Read(Path.Combine(_options.DeploymentBackupsDirectory, _realKey, "b1"), "manifest.json"));
        Assert.Equal(
            [Path.Combine(_options.FolderLinksDirectory, _linkKey + ".json")],
            _files.AllPaths.Where(path => path.Contains(_linkKey, StringComparison.Ordinal)));
    }

    [Fact]
    public void For_ModsOnUnderBothNames_KeepsEachApart()
    {
        Add(_options.DeploymentsDirectory, _linkKey + ".json", ModsOn("linked"));
        Add(_options.DeploymentsDirectory, _realKey + ".json", ModsOn("direct"));

        Assert.Equal(_linkKey, _keys.For(_link));
        Assert.Equal(_realKey, _keys.For(_real));
        Assert.Equal(ModsOn("linked"), Read(_options.DeploymentsDirectory, _linkKey + ".json"));
        Assert.Equal(ModsOn("direct"), Read(_options.DeploymentsDirectory, _realKey + ".json"));
    }

    [Fact]
    public void For_NothingOnUnderTheRealName_TakesTheLinksRecord()
    {
        Add(_options.DeploymentsDirectory, _linkKey + ".json", ModsOn("linked"));
        Add(_options.DeploymentsDirectory, _realKey + ".json", NothingOn);

        Assert.Equal(_realKey, _keys.For(_link));
        Assert.Equal(ModsOn("linked"), Read(_options.DeploymentsDirectory, _realKey + ".json"));
    }

    [Fact]
    public void For_NothingOnUnderTheLinksName_UsesTheRealRecordAndJoinsTheBackups()
    {
        Add(_options.DeploymentsDirectory, _linkKey + ".json", NothingOn);
        Add(_options.DeploymentsDirectory, _realKey + ".json", ModsOn("direct"));
        Add(Path.Combine(_options.DeploymentBackupsDirectory, _linkKey, "b1"), "manifest.json", "the link's");
        Add(Path.Combine(_options.DeploymentBackupsDirectory, _realKey, "b2"), "manifest.json", "the folder's");

        Assert.Equal(_realKey, _keys.For(_link));
        Assert.Equal(ModsOn("direct"), Read(_options.DeploymentsDirectory, _realKey + ".json"));
        Assert.Equal("the link's", Read(Path.Combine(_options.DeploymentBackupsDirectory, _realKey, "b1"), "manifest.json"));
        Assert.Equal("the folder's", Read(Path.Combine(_options.DeploymentBackupsDirectory, _realKey, "b2"), "manifest.json"));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("null")]
    public void For_AnUnreadableRecordUnderTheRealName_IsNeverReplaced(string unreadable)
    {
        Add(_options.DeploymentsDirectory, _linkKey + ".json", ModsOn("linked"));
        Add(_options.DeploymentsDirectory, _realKey + ".json", unreadable);

        Assert.Equal(_linkKey, _keys.For(_link));
        Assert.Equal(unreadable, Read(_options.DeploymentsDirectory, _realKey + ".json"));
    }

    [Fact]
    public void For_AnUnfinishedChangeUnderTheLinksName_StaysUntilItIsSettled()
    {
        Add(_options.DeploymentsDirectory, _linkKey + ".json", ModsOn("linked"));
        Add(_options.DeploymentsDirectory, _linkKey + ".journal.json", "{}");

        Assert.Equal(_linkKey, _keys.For(_link));

        _files.File.Delete(Path.Combine(_options.DeploymentsDirectory, _linkKey + ".journal.json"));
        Assert.Equal(_realKey, _keys.For(_link));
    }

    [Fact]
    public void For_ARecordThatCannotBeMovedNow_IsStillFoundWhereItIs()
    {
        Add(_options.DeploymentsDirectory, _linkKey + ".json", ModsOn("linked"));
        _files.GetFile(Path.Combine(_options.DeploymentsDirectory, _linkKey + ".json")).AllowedFileShare = FileShare.None;

        Assert.Equal(_linkKey, _keys.For(_link));
    }

    [Fact]
    public void For_TheLinksModsCarriedOver_TakesTheirGameHistoryToo()
    {
        Add(_options.DeploymentsDirectory, _linkKey + ".json", ModsOn("linked"));
        Add(_options.PlayHistoryDirectory, _linkKey + ".json", "the link's games");
        Add(_options.PlayHistoryDirectory, _realKey + ".json", "games with no mods");

        Assert.Equal(_realKey, _keys.For(_link));
        Assert.Equal("the link's games", Read(_options.PlayHistoryDirectory, _realKey + ".json"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void For_AProblemSearchWithEveryModOff_IsInUse(bool throughTheLink)
    {
        var (searching, other) = throughTheLink ? (_linkKey, _realKey) : (_realKey, _linkKey);
        Add(_options.DeploymentsDirectory, searching + ".json", NothingOn);
        Add(_options.ProblemSearchesDirectory, searching + ".json", "search");
        Add(_options.DeploymentsDirectory, other + ".json", ModsOn("other"));

        Assert.Equal(_linkKey, _keys.For(_link));
        Assert.Equal("search", Read(_options.ProblemSearchesDirectory, searching + ".json"));
        Assert.Equal(ModsOn("other"), Read(_options.DeploymentsDirectory, other + ".json"));
    }

    [Fact]
    public void For_ASearchLeftBehindWhenTheRecordHadGoneOver_FollowsIt()
    {
        Add(_options.ProblemSearchesDirectory, _linkKey + ".json", "search");
        Add(_options.DeploymentsDirectory, _realKey + ".json", ModsOn("linked"));

        Assert.Equal(_realKey, _keys.For(_link));
        Assert.Equal("search", Read(_options.ProblemSearchesDirectory, _realKey + ".json"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void For_TheFolderMovedAndItsLinkChanged_TakesTheRecordAlong(bool stillALink)
    {
        _keys.For(_link);
        Add(_options.DeploymentsDirectory, _realKey + ".json", ModsOn("linked"));
        Add(Path.Combine(_options.DeploymentBackupsDirectory, _realKey, "b1"), "manifest.json", "backup");
        var moved = stillALink ? MockUnixSupport.Path(@"E:\BioWare\Dragon Age") : _link;
        _files.Directory.Delete(_link);
        _files.Directory.Delete(_real);
        Relink(moved);

        var key = _keys.For(_link);

        Assert.Equal(DocumentsKey.For(moved), key);
        Assert.Equal(ModsOn("linked"), Read(_options.DeploymentsDirectory, key + ".json"));
        Assert.Equal("backup", Read(Path.Combine(_options.DeploymentBackupsDirectory, key, "b1"), "manifest.json"));
        Assert.Equal(key, _keys.For(_link));
    }

    [Fact]
    public void For_ALinkPointedAtAnotherFolder_LeavesTheFirstFoldersRecord()
    {
        _keys.For(_link);
        Add(_options.DeploymentsDirectory, _realKey + ".json", ModsOn("first"));
        var other = MockUnixSupport.Path(@"E:\Other\Dragon Age");
        _files.Directory.Delete(_link);
        Relink(other);

        Assert.Equal(DocumentsKey.For(other), _keys.For(_link));
        Assert.Equal(ModsOn("first"), Read(_options.DeploymentsDirectory, _realKey + ".json"));
        Assert.Equal(_realKey, _keys.For(_real));
    }

    private void Relink(string folder)
    {
        _files.AddDirectory(folder);
        if (folder != _link)
        {
            _files.Directory.CreateSymbolicLink(_link, folder);
        }
    }

    private static string ModsOn(string id) => $$"""{"activeModIds":["{{id}}"],"files":[],"addedAddIns":[]}""";

    private void Add(string folder, string name, string content) => _files.AddFile(Path.Combine(folder, name), new MockFileData(content));

    private string Read(string folder, string name) => _files.File.ReadAllText(Path.Combine(folder, name));
}
