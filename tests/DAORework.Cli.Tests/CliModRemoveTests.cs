using System.IO.Abstractions.TestingHelpers;
using DAORework.Cli.Composition;
using Xunit;

namespace DAORework.Cli.Tests;

/// <summary>mods remove end to end (ADR-0039, P2.6-82): the preview, the turn-off first, and the Recycle Bin.</summary>
public sealed class CliModRemoveTests : IDisposable
{
    private static readonly string _documents = MockUnixSupport.Path(@"C:\Users\Me\Documents\BioWare\Dragon Age");
    private static readonly string _deployed = Path.Combine(_documents, "AddIns", "Extra_Dog_Slot", "dog.gda");

    private readonly CliTestHost _host = new();
    private readonly string _dog;
    private readonly string _hair;

    public CliModRemoveTests()
    {
        _host.FileSystem.AddFile(Path.Combine(_documents, "Settings", "AddIns.xml"), new MockFileData("<AddInsList>\r\n</AddInsList>"));
        _host.Run("init", "Mods");
        _host.Run("profile", "set-path", "Mods", "documents", _documents);
        _dog = Import(@"C:\Downloads\dog.dazip", CliModChangeTests.Dazip());
        _hair = Import(@"C:\Downloads\Hair Pack.zip", CliModLibraryTests.Zip(("hair.dds", "hair")));
    }

    public void Dispose() => _host.Dispose();

    [Fact]
    public void DryRun_ShowsWhatGoes_AndRemovesNothing()
    {
        var result = _host.Run("mods", "remove", _hair, "-p", "Mods", "--dry-run");

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Contains($"Remove Hair Pack ({_hair}) from the library: 4 B, added from Hair Pack.zip.", result.Output, StringComparison.Ordinal);
        Assert.Contains("It goes to the Recycle Bin", result.Output, StringComparison.Ordinal);
        Assert.Contains("Dry run: nothing was changed.", result.Output, StringComparison.Ordinal);
        Assert.Empty(_host.RecycleBin.Sent);
        Assert.Contains(_hair, Library(), StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutYes_WhenTheConsoleCannotAsk_RemovesNothing()
    {
        var result = _host.Run("mods", "remove", _hair, "-p", "Mods");

        Assert.Equal(ExitCodes.Failure, result.ExitCode);
        Assert.Contains("add --yes", result.Output, StringComparison.Ordinal);
        Assert.Empty(_host.RecycleBin.Sent);
    }

    [Fact]
    public void AModThatIsOff_GoesToTheRecycleBin()
    {
        var result = _host.Run("mods", "remove", _hair, "-p", "Mods", "--yes");

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Contains("Removed Hair Pack from the library.", result.Output, StringComparison.Ordinal);
        Assert.EndsWith(".mod.json", _host.RecycleBin.Sent[0], StringComparison.Ordinal);
        Assert.DoesNotContain(_hair, Library(), StringComparison.Ordinal);
        Assert.Contains(_dog, Library(), StringComparison.Ordinal);
    }

    [Fact]
    public void AModThatIsOn_IsTurnedOffFirst_ThenRemoved()
    {
        _host.Run("mods", "activate", _dog, _hair, "-p", "Mods", "--yes");

        var result = _host.Run("mods", "remove", _dog, "-p", "Mods", "--yes");

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Contains("It's on, so it's turned off first:", result.Output, StringComparison.Ordinal);
        Assert.Contains("Undo with: mods rollback", result.Output, StringComparison.Ordinal);
        Assert.False(_host.FileSystem.File.Exists(_deployed));
        Assert.DoesNotContain(_dog, Library(), StringComparison.Ordinal);
        Assert.Contains($"Active, lowest priority first: {_hair}", _host.Run("mods", "status", "-p", "Mods").Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Mods")]
    [InlineData("Linked")]
    public void AModThatIsOn_WithAnotherProfileOnALinkToTheSameFolder_IsRemoved(string profile)
    {
        var link = MockUnixSupport.Path(@"C:\Linked");
        _host.FileSystem.Directory.CreateSymbolicLink(link, _documents);
        _host.Run("init", "Linked");
        _host.Run("profile", "set-path", "Linked", "documents", link);
        _host.Run("mods", "activate", _dog, "-p", "Mods", "--yes");

        var result = _host.Run("mods", "remove", _dog, "-p", profile, "--yes");

        Assert.True(result.ExitCode == ExitCodes.Success, result.Output);
        Assert.DoesNotContain(_dog, Library(), StringComparison.Ordinal);
    }

    [Fact]
    public void SeveralMods_AreRemovedOneAfterAnother()
    {
        _host.Run("mods", "activate", _dog, _hair, "-p", "Mods", "--yes");

        var dryRun = _host.Run("mods", "remove", _dog, _hair, "-p", "Mods", "--dry-run");
        var result = _host.Run("mods", "remove", _dog, _hair, _dog.ToUpperInvariant(), "-p", "Mods", "--yes");

        Assert.Contains("Each mod was planned as if it were the only one", dryRun.Output, StringComparison.Ordinal);
        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Contains("The mod library is empty", Library(), StringComparison.Ordinal);
        Assert.Contains("No mods are active", _host.Run("mods", "status", "-p", "Mods").Output, StringComparison.Ordinal);
    }

    [Fact]
    public void OnInAnotherProfile_IsBlocked_AndStaysInTheLibrary()
    {
        var other = MockUnixSupport.Path(@"D:\Elsewhere\BioWare\Dragon Age");
        _host.FileSystem.AddDirectory(Path.Combine(other, "packages", "core", "override"));
        _host.Run("init", "Other");
        _host.Run("profile", "set-path", "Other", "documents", other);
        _host.Run("mods", "activate", _hair, "-p", "Other", "--yes");

        var result = _host.Run("mods", "remove", _hair, "-p", "Mods", "--yes");

        Assert.Equal(ExitCodes.Failure, result.ExitCode);
        Assert.Contains("Blocked; nothing will be changed:", result.Output, StringComparison.Ordinal);
        Assert.Contains("Hair Pack is on in", result.Output, StringComparison.Ordinal);
        Assert.Contains(_hair, Library(), StringComparison.Ordinal);
    }

    [Fact]
    public void AnIdNotInTheLibrary_Fails()
    {
        var result = _host.Run("mods", "remove", "nope-1234", "-p", "Mods", "--yes");

        Assert.Equal(ExitCodes.Failure, result.ExitCode);
        Assert.Contains("isn't in your Library", result.Output, StringComparison.Ordinal);
    }

    private string Import(string download, byte[] bytes)
    {
        var path = MockUnixSupport.Path(download);
        _host.FileSystem.AddFile(path, new MockFileData(bytes));
        var imported = _host.Run("mods", "import", path).Output;
        return imported[(imported.IndexOf(" as ", StringComparison.Ordinal) + 4)..imported.IndexOf(',', StringComparison.Ordinal)];
    }

    private string Library() => _host.Run("mods", "library").Output;
}
