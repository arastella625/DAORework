using System.IO.Abstractions.TestingHelpers;
using DAORework.Cli.Composition;
using Xunit;

namespace DAORework.Cli.Tests;

/// <summary>A mod with options on the command line (ADR-0053). Until <c>--option</c> (P2.6-86) it is refused, and says why.</summary>
public sealed class CliModOptionsTests : IDisposable
{
    private static readonly string _documents = MockUnixSupport.Path(@"C:\Users\Me\Documents\BioWare\Dragon Age");

    private readonly CliTestHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact]
    public void Activate_AModWithOptions_IsBlocked_AndNamesThem()
    {
        _host.FileSystem.AddFile(Path.Combine(_documents, "Settings", "AddIns.xml"), new MockFileData("<AddInsList>\r\n</AddInsList>"));
        _host.Run("init", "Mods");
        _host.Run("profile", "set-path", "Mods", "documents", _documents);
        var download = MockUnixSupport.Path(@"C:\Downloads\Weapons.zip");
        _host.FileSystem.AddFile(download, new MockFileData(CliModLibraryTests.Zip(("rules_core/Vanilla/rules_core.ncs", "v"), ("rules_core/Tweaks/rules_core.ncs", "t"))));
        var imported = _host.Run("mods", "import", download).Output;
        var id = imported[(imported.IndexOf(" as ", StringComparison.Ordinal) + 4)..imported.IndexOf(',', StringComparison.Ordinal)];

        var result = _host.Run("mods", "activate", id, "-p", "Mods", "--yes");

        Assert.Equal(ExitCodes.Failure, result.ExitCode);
        Assert.Contains("Weapons comes with options. Pick one for rules_core: Tweaks, Vanilla.", result.Output, StringComparison.Ordinal);
        Assert.DoesNotContain(_host.FileSystem.AllFiles, f => f.EndsWith("rules_core.ncs", StringComparison.Ordinal) && f.StartsWith(_documents, StringComparison.Ordinal));
    }
}
