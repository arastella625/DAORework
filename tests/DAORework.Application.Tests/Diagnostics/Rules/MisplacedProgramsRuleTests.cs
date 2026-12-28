using DAORework.Application.Abstractions;
using DAORework.Application.Diagnostics.Rules;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Planning;
using DAORework.Core.Profiles;
using Xunit;

namespace DAORework.Application.Tests.Diagnostics.Rules;

/// <summary>P2.8-10 (ADR-0033 §6a): plugins placed before DAORework knew where they go.</summary>
public sealed class MisplacedProgramsRuleTests
{
    private static readonly string _install = TestPaths.Root("Game");

    private readonly InMemoryDeploymentStores _records = new();
    private readonly Library _library = new();

    [Theory]
    [InlineData("bin_ship/nologin.dll", true)]
    [InlineData("bin_ship/daolib/plugins/nologin/nologin.dll", false)]
    public async Task EvaluateAsync_APluginThatIsOn_IsNamedOnlyWhereNothingLoadsIt(string placedAt, bool named)
    {
        _library.Add("NoLogin", ModKind.GameProgram, "nologin/nologin.dll");
        await _records.SaveAsync(_install, new DeploymentRecord(["NoLogin"], [new RecordedFile(placedAt, "h", "NoLogin")], []));

        var issues = await Evaluate();

        Assert.Equal(named, issues.Count == 1);
        Assert.All(issues, i =>
        {
            Assert.Equal((DiagnosticSeverity.Warning, DiagnosticCodes.ModProgramMisplaced), (i.Severity, i.Code));
            Assert.Equal("On, but in a folder where nothing loads it: NoLogin.", i.Message);
            Assert.StartsWith("Turn each one off and on again.", i.Recommendation, StringComparison.Ordinal);
        });
    }

    [Theory]
    [InlineData("bin_ship/dinput8.dll", "dao-lib")]
    [InlineData("bin_ship/daolib/plugins/x/x.dll", "x")]
    [InlineData("bin_ship/other.dll", "fixes/dxvk-1")]
    public async Task EvaluateAsync_NothingThatCouldBeMisplaced_NeverReadsTheLibrary(string placedAt, string modId)
    {
        _library.Failure = new InvalidOperationException("The Library was read.");
        await _records.SaveAsync(_install, new DeploymentRecord([modId], [new RecordedFile(placedAt, "h", modId)], []));

        Assert.Empty(await Evaluate());
    }

    [Fact]
    public async Task EvaluateAsync_ALibraryThatCantBeRead_WarnsInsteadOfStoppingTheCheck()
    {
        _library.Failure = new InvalidDataException("written by a newer DAORework");
        await _records.SaveAsync(_install, new DeploymentRecord(["x"], [new RecordedFile("bin_ship/x.dll", "h", "x")], []));

        Assert.Contains("written by a newer DAORework", Assert.Single(await Evaluate()).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EvaluateAsync_NoInstallFolder_ReportsNothing()
    {
        Assert.Empty(await new MisplacedProgramsRule(_records, _library).EvaluateAsync(new RuntimeProfile()));
    }

    private Task<IReadOnlyList<DiagnosticIssue>> Evaluate() =>
        new MisplacedProgramsRule(_records, _library).EvaluateAsync(new RuntimeProfile { InstallDirectory = _install });

    private sealed class Library : IModLibrary
    {
        private readonly List<LibraryEntry> _entries = [];

        public Exception? Failure { get; set; }

        public void Add(string name, ModKind kind, params string[] files) =>
            _entries.Add(new LibraryEntry(new LibraryMod(name, name, kind, [.. files.Select(f => new LibraryModFile(f, 1, "h"))]), name + ".zip", "sha", DateTimeOffset.UnixEpoch));

        public Task<IReadOnlyList<LibraryEntry>> ListAsync(CancellationToken cancellationToken = default) =>
            Failure is null ? Task.FromResult<IReadOnlyList<LibraryEntry>>(_entries) : Task.FromException<IReadOnlyList<LibraryEntry>>(Failure);

        public Task<Result<LibraryImport>> ImportAsync(string sourcePath, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Result<string>> ReadTextAsync(string modId, string relativePath, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Result<LibraryModFile>> StoreCombinedAsync(string fileName, string text, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
