using DAORework.Core.Mods.Backups;
using DAORework.FaultInjection.Tests.Gate;
using Xunit;

namespace DAORework.FaultInjection.Tests;

/// <summary>Two profiles on one documents folder, one of them through a junction, share its record (ADR-0012, amended), on a real disk.</summary>
public sealed class LinkedDocumentsFolderTests : IDisposable
{
    private const string Linked = "Linked";

    private readonly GateFolders _folders = new();
    private readonly IReadOnlyDictionary<string, string> _ids;
    private readonly FolderLink _link;

    public LinkedDocumentsFolderTests()
    {
        _ids = GateFixtures.Prepare(_folders);
        _link = new FolderLink(_folders.Documents);
        GateFixtures.Cli(_folders, "init", Linked);
        GateFixtures.Cli(_folders, "profile", "set-path", Linked, "documents", _link.Path);
    }

    public void Dispose()
    {
        _link.Dispose();
        _folders.Dispose();
    }

    [Fact]
    public void AModTurnedOnThroughOnePath_IsOnThroughTheOther()
    {
        Mods("activate", GateFixtures.Profile, "{override}");

        Assert.Contains(_ids["{override}"], Status(Linked), StringComparison.Ordinal);
    }

    [Fact]
    public void TwoModsWithOneFileName_TurnedOnThroughEachPath_LeaveOneCopy()
    {
        Mods("activate", GateFixtures.Profile, "{override}");
        Mods("activate", Linked, "{override-hd}");

        Assert.Single(Directory.GetFiles(_folders.Documents, "t0.dds", SearchOption.AllDirectories));
    }

    [Fact]
    public void TurningAModOffThroughTheOtherPath_LeavesTheFolderAsItBegan()
    {
        var before = FolderState.FilesIn(_folders.Documents);
        Mods("activate", GateFixtures.Profile, "{addin}", "{override}");
        Mods("deactivate", Linked, "{addin}", "{override}");

        Assert.Equal(before, FolderState.FilesIn(_folders.Documents));
    }

    [Fact]
    public void ModsAnOlderVersionTurnedOnThroughTheLink_AreKeptAndCanBeUndone()
    {
        var before = FolderState.FilesIn(_folders.Documents);
        Mods("activate", Linked, "{addin}", "{override}");
        UnderTheLinksOwnName();

        Assert.Contains(_ids["{override}"], Status(Linked), StringComparison.Ordinal);
        Assert.Contains(_ids["{override}"], Status(GateFixtures.Profile), StringComparison.Ordinal);

        GateFixtures.Cli(_folders, "mods", "rollback", "-p", GateFixtures.Profile, "--yes");
        Assert.Equal(before, FolderState.FilesIn(_folders.Documents));
    }

    [Fact]
    public void AChangeMadeThroughALinkThatHasGone_CanBeUndoneThroughTheFolder()
    {
        var before = FolderState.FilesIn(_folders.Documents);
        Mods("activate", Linked, "{addin}", "{override}");
        _link.Dispose();

        GateFixtures.Cli(_folders, "mods", "rollback", "-p", GateFixtures.Profile, "--yes");

        Assert.Equal(before, FolderState.FilesIn(_folders.Documents));
    }

    /// <summary>Puts the record and the backups where a version before the amendment kept them: under the link's path as written.</summary>
    private void UnderTheLinksOwnName()
    {
        var written = DocumentsKey.For(_link.Path);
        var deployments = Path.Combine(_folders.AppData, "deployments");
        var backups = Path.Combine(_folders.AppData, "deployment-backups");
        File.Move(Assert.Single(Directory.GetFiles(deployments, "*.json")), Path.Combine(deployments, written + ".json"));
        Directory.Move(Assert.Single(Directory.GetDirectories(backups)), Path.Combine(backups, written));
    }

    private void Mods(string verb, string profile, params string[] mods) =>
        GateFixtures.Cli(_folders, ["mods", verb, .. GateFixtures.Resolve(mods, _ids), "-p", profile, "--yes"]);

    private string Status(string profile) => GateFixtures.Cli(_folders, "mods", "status", "-p", profile).Output;
}
