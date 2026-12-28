using DAORework.Application.Abstractions;
using DAORework.Application.Profiles;
using DAORework.Application.Support;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Launching;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Planning;
using DAORework.Core.Profiles;
using DAORework.Core.Support;
using Xunit;

namespace DAORework.Application.Tests.Support;

/// <summary>The details to paste when asking for help (MOCK-PASSES M7): folders, mods on and the last check, nothing sent.</summary>
public sealed class DescribeForHelpTests
{
    private static readonly string _documents = TestPaths.Root("Users", "Me", "Documents", "BioWare", "Dragon Age");

    private readonly InMemoryProfileRepository _profiles = new();
    private readonly InMemoryDeploymentStores _records = new();
    private readonly FakeKnownFolders _knownFolders = new();
    private readonly List<LibraryEntry> _library = [Entry("hair", "Blue Hair"), Entry("faces", "More Faces")];

    public DescribeForHelpTests()
    {
        _profiles.Profiles["Wilds"] = new RuntimeProfile
        {
            Name = "Wilds",
            InstallDirectory = TestPaths.Root("Games", "Dragon Age"),
            UserDocumentsDirectory = _documents,
        };
    }

    [Fact]
    public async Task ExecuteAsync_UnknownProfile_FailsAsGetProfileDoes()
    {
        var result = await Describe(new DescribeForHelpRequest("Nope", []));

        Assert.Equal(DiagnosticCodes.ProfileNotFound, result.Error?.Code);
    }

    [Fact]
    public async Task ExecuteAsync_ModsOn_AreListedInOrder_ByName()
    {
        await _records.SaveAsync(_documents, new DeploymentRecord(["faces", "hair", "gone-1234"], [], []));

        var text = (await Describe(new DescribeForHelpRequest("Wilds", []))).Value.ReplaceLineEndings("\n");

        Assert.Contains("3 mods on, in order:\n- More Faces\n- Blue Hair\n- gone-1234\n", text, StringComparison.Ordinal); // One gone from the Library keeps its id.
    }

    [Fact]
    public async Task ExecuteAsync_NoModsOn_SaysSo()
    {
        var text = (await Describe(new DescribeForHelpRequest("Wilds", []))).Value;

        Assert.Contains("Mods on: none.", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_ARecordThatCantBeRead_SaysSo_AndTheRestStillComes()
    {
        var text = (await new DescribeForHelp(new GetProfile(_profiles), new UnreadableRecords(), new Library(_library), _knownFolders)
            .ExecuteAsync(new DescribeForHelpRequest("Wilds", []))).Value;

        Assert.Contains("Mods on: couldn't be read.", text, StringComparison.Ordinal);
        Assert.Contains("Profile: Wilds", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_TheUsersName_IsTakenOutOfEveryFolder()
    {
        var text = (await Describe(new DescribeForHelpRequest("Wilds", []))).Value;

        Assert.DoesNotContain(_knownFolders.UserProfile, text, StringComparison.Ordinal);
        Assert.Contains($"Saves and mods folder: {PathRedactor.ForUserProfile(_knownFolders.UserProfile).Redact(_documents)}", text, StringComparison.Ordinal);
        Assert.Contains(PathRedactor.Placeholder, text, StringComparison.Ordinal);
        Assert.Contains($"Game folder: {TestPaths.Root("Games", "Dragon Age")}", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_AnAccountFolderOutsideUsers_HasItsNameTakenOutToo()
    {
        var knownFolders = new FakeKnownFolders { UserProfile = TestPaths.Root("Accounts", "wren") };
        _profiles.Profiles["Wilds"] = _profiles.Profiles["Wilds"] with { InstallDirectory = TestPaths.Root("Accounts", "wren", "Games", "Dragon Age") };

        var text = (await new DescribeForHelp(new GetProfile(_profiles), _records, new Library(_library), knownFolders)
            .ExecuteAsync(new DescribeForHelpRequest("Wilds", []))).Value;

        Assert.DoesNotContain("wren", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_TheLastCheck_SaysWhatsWrongFirst_WithEachCode()
    {
        DiagnosticIssue[] check =
        [
            new(DiagnosticSeverity.Info, DiagnosticCodes.ProfileValid, "Fine."),
            new(DiagnosticSeverity.Warning, DiagnosticCodes.LargeAddressAwareDisabled, "Only 2 GB."),
            new(DiagnosticSeverity.Error, DiagnosticCodes.GameExecutableMissing, "No game."),
        ];

        var text = (await Describe(new DescribeForHelpRequest("Wilds", check))).Value.ReplaceLineEndings("\n");

        Assert.Contains(
            $"The last check:\n- Error: No game. ({DiagnosticCodes.GameExecutableMissing})\n- Warning: Only 2 GB. ({DiagnosticCodes.LargeAddressAwareDisabled})\n- Info: Fine. ({DiagnosticCodes.ProfileValid})",
            text,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_NoCheckYet_AndTheLauncher_AreSaidPlainly()
    {
        _profiles.Profiles["Wilds"] = _profiles.Profiles["Wilds"] with { LaunchTarget = LaunchTarget.OfficialLauncher };

        var text = (await Describe(new DescribeForHelpRequest("Wilds", null))).Value;

        Assert.Contains("The last check: not run yet.", text, StringComparison.Ordinal);
        Assert.Contains("Play starts: the launcher", text, StringComparison.Ordinal);
        Assert.StartsWith("DAORework ", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_ACheckThatFoundNothing_IsntSaidToBeNotRun()
    {
        var text = (await Describe(new DescribeForHelpRequest("Wilds", []))).Value;

        Assert.Contains("The last check: found nothing.", text, StringComparison.Ordinal);
        Assert.DoesNotContain("not run yet", text, StringComparison.Ordinal);
    }

    private static LibraryEntry Entry(string id, string name) => new(new LibraryMod(id, name, ModKind.Override, []), $"{name}.zip", "sha", DateTimeOffset.UnixEpoch);

    private Task<Result<string>> Describe(DescribeForHelpRequest request) =>
        new DescribeForHelp(new GetProfile(_profiles), _records, new Library(_library), _knownFolders).ExecuteAsync(request);

    private sealed class Library(IReadOnlyList<LibraryEntry> entries) : IModLibrary
    {
        public Task<Result<LibraryImport>> ImportAsync(string sourcePath, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<LibraryEntry>> ListAsync(CancellationToken cancellationToken = default) => Task.FromResult(entries);

        public Task<Result<string>> ReadTextAsync(string modId, string relativePath, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Result<LibraryModFile>> StoreCombinedAsync(string fileName, string text, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class UnreadableRecords : IDeploymentRecordStore
    {
        public Task<Result<DeploymentRecord>> LoadAsync(string documentsDirectory, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Failure<DeploymentRecord>(new Error(DiagnosticCodes.ModRecordUnreadable, "The record couldn't be read.")));

        public Task SaveAsync(string documentsDirectory, DeploymentRecord record, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
