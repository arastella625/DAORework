using System.IO.Abstractions.TestingHelpers;
using DAORework.Cli.Composition;
using Xunit;

namespace DAORework.Cli.Tests;

/// <summary>A mod with options on the command line (ADR-0053, P2.6-86): refused until <c>--option</c> picks for each choice.</summary>
public sealed class CliModOptionsTests : IDisposable
{
    private static readonly string _documents = MockUnixSupport.Path(@"C:\Users\Me\Documents\BioWare\Dragon Age");

    private readonly CliTestHost _host = new();
    private readonly string _id;

    public CliModOptionsTests()
    {
        _host.FileSystem.AddFile(Path.Combine(_documents, "Settings", "AddIns.xml"), new MockFileData("<AddInsList>\r\n</AddInsList>"));
        _host.Run("init", "Mods");
        _host.Run("profile", "set-path", "Mods", "documents", _documents);
        var download = MockUnixSupport.Path(@"C:\Downloads\Weapons.zip");
        _host.FileSystem.AddFile(download, new MockFileData(CliModLibraryTests.Zip(("rules_core/Vanilla/rules_core.ncs", "v"), ("rules_core/Tweaks/rules_core.ncs", "t"))));
        var imported = _host.Run("mods", "import", download).Output;
        _id = imported[(imported.IndexOf(" as ", StringComparison.Ordinal) + 4)..imported.IndexOf(',', StringComparison.Ordinal)];
    }

    public void Dispose() => _host.Dispose();

    [Fact]
    public void Activate_WithoutAPick_IsBlocked_AndSaysWhatToType()
    {
        var result = _host.Run("mods", "activate", _id, "-p", "Mods", "--yes");

        Assert.Equal(ExitCodes.Failure, result.ExitCode);
        Assert.Contains($"Weapons comes with options. Pick one for rules_core: Tweaks, Vanilla. On the command line: --option \"{_id}:rules_core=<option>\"", result.Output, StringComparison.Ordinal);
        Assert.Empty(Placed());
    }

    [Fact]
    public void Activate_WithAPick_PlacesOnlyThatCopy()
    {
        var result = _host.Run("mods", "activate", _id, "-p", "Mods", "--yes", "--option", "rules_core=Vanilla");

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Equal("v", _host.FileSystem.File.ReadAllText(Assert.Single(Placed())));
    }

    [Fact]
    public void Activate_AModAlreadyOn_WithAnotherPick_SwapsItsCopy()
    {
        _host.Run("mods", "activate", _id, "-p", "Mods", "--yes", "--option", "rules_core=Vanilla");

        var result = _host.Run("mods", "activate", _id, "-p", "Mods", "--yes", "--option", "rules_core=Tweaks");

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Equal("t", _host.FileSystem.File.ReadAllText(Assert.Single(Placed())));
    }

    [Fact]
    public void Activate_WithAnOptionThatIsNotThere_ChangesNothing_AndListsThem()
    {
        var result = _host.Run("mods", "activate", _id, "-p", "Mods", "--yes", "--option", "rules_core=Sharp");

        Assert.Equal(ExitCodes.Failure, result.ExitCode);
        Assert.Contains("--option rules_core=Sharp doesn't name an option.", result.Output, StringComparison.Ordinal);
        Assert.Contains("The options for rules_core are: Tweaks, Vanilla.", result.Output, StringComparison.Ordinal);
        Assert.Empty(Placed());
    }

    [Fact]
    public void Activate_WithTwoPicksForOneChoice_OrAnIdNotInTheLibrary_ChangesNothing()
    {
        var twice = _host.Run("mods", "activate", _id, "-p", "Mods", "--yes", "--option", "rules_core=Vanilla", "--option", "rules_core=Tweaks");
        var missing = _host.Run("mods", "activate", "weapns-1", "-p", "Mods", "--yes", "--option", "rules_core=Vanilla");

        Assert.Equal(ExitCodes.Failure, twice.ExitCode);
        Assert.Contains("--option rules_core=Tweaks picks for a choice already picked.", twice.Output, StringComparison.Ordinal);
        Assert.Contains("Not in the library: weapns-1.", missing.Output, StringComparison.Ordinal);
        Assert.Empty(Placed());
    }

    private List<string> Placed() =>
        [.. _host.FileSystem.AllFiles.Where(f => f.EndsWith("rules_core.ncs", StringComparison.Ordinal) && f.StartsWith(_documents, StringComparison.Ordinal))];
}
