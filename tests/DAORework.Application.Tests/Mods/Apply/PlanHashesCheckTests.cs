using DAORework.Application.Abstractions;
using DAORework.Application.Mods.Apply;
using DAORework.Application.Mods.Backups;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Conflicts;
using DAORework.Core.Mods.Planning;
using Xunit;

namespace DAORework.Application.Tests.Mods.Apply;

/// <summary>ADR-0062: a plan may take hashes from memory, so the files it relied on are read again before a change.</summary>
public sealed class PlanHashesCheckTests
{
    private const string Documents = "C:/Docs";
    private const string Kept = "packages/core/override/DAORework/hair/hair.dds";
    private const string Replaced = "packages/core/override/DAORework/ui/ui.gda";
    private const string MovedFrom = "packages/core/override/hair.dds";

    private readonly InMemoryDeploymentStores _stores = new();
    private readonly FakeDeploymentBackupStore _backups = new();
    private readonly FreshHashes _disk = new();

    [Fact]
    public async Task AFileThePlanKeepsAsItIs_ThatChanged_StopsTheChangeBeforeAnythingIsBackedUpOrWritten()
    {
        _disk.Hashes[Kept] = "someone-elses";

        var result = await ApplyAsync(Plan([], new RecordedFile(Kept, "h1", "hair")));

        Assert.Equal(DiagnosticCodes.ModApplyFailed, result.Error!.Code);
        Assert.Contains(Kept, result.Error.Message, StringComparison.Ordinal);
        Assert.Empty(_backups.Backups);
        Assert.Null(_stores.Journal);
        Assert.Null(_stores.Saved);
    }

    [Fact]
    public async Task AFileThePlanKeepsAsItIs_ThatIsGone_StopsTheChange()
    {
        var result = await ApplyAsync(Plan([], new RecordedFile(Kept, "h1", "hair")));

        Assert.Equal(DiagnosticCodes.ModApplyFailed, result.Error!.Code);
        Assert.Null(_stores.Saved);
    }

    [Fact]
    public async Task AFileThePlanKeepsAsItIs_StillTheSame_LetsTheChangeRun()
    {
        _disk.Hashes[Kept] = "H1";
        var copy = new PlanOperation(PlanAction.Copy, "packages/core/override/DAORework/hair/eyes.dds", "hair", null, null);

        var result = await ApplyAsync(Plan([copy], new RecordedFile(Kept, "h1", "hair")));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal([Kept], _stores.Saved!.Files.Select(f => f.TargetPath));
    }

    [Fact]
    public async Task AFileTheRecordAlreadyHad_AsItWas_IsNotReadAgain_SoOneChangedOutsideDAOReworkDoesNotStopTheChange()
    {
        // The owner's d3d9.dll: recorded as DXVK, replaced by another tool since. Turning on DAO Lib leaves it alone.
        const string Dxvk = "bin_ship/d3d9.dll";
        _disk.Hashes[Dxvk] = "another-tools";
        var dxvk = new RecordedFile(Dxvk, "dxvk", "fixes/dxvk");
        var plan = Plan([], dxvk) with { CurrentRecord = new DeploymentRecord(["fixes/dxvk"], [dxvk with { Sha256 = "DXVK" }], []) };

        var result = await new PlanHashesCheck(_disk).ExecuteAsync(Documents, plan);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Empty(_disk.AskedFor);
    }

    [Fact]
    public async Task AFileTheRecordHadForAnotherHash_IsStillReadAgain()
    {
        _disk.Hashes[Kept] = "someone-elses";
        var plan = Plan([], new RecordedFile(Kept, "h2", "hair")) with
        {
            CurrentRecord = new DeploymentRecord(["hair"], [new RecordedFile(Kept, "h1", "hair")], []),
        };

        Assert.Equal(DiagnosticCodes.ModApplyFailed, (await new PlanHashesCheck(_disk).ExecuteAsync(Documents, plan)).Error!.Code);
    }

    /// <summary>DXVK looked replaced from a remembered hash, so the plan forgot its file and left it in the game folder.</summary>
    [Theory]
    [InlineData("DXVK", false)]
    [InlineData("another-tools", true)]
    [InlineData(null, true)]
    public async Task AFileThePlanDropsFromTheRecord_MustReallyBeChangedOrGone(string? onDisk, bool goesAhead)
    {
        const string Dxvk = "bin_ship/d3d9.dll";
        if (onDisk is not null)
        {
            _disk.Hashes[Dxvk] = onDisk;
        }

        var plan = Plan([]) with { CurrentRecord = new DeploymentRecord(["fixes/dxvk"], [new RecordedFile(Dxvk, "dxvk", "fixes/dxvk")], []) };

        var result = await new PlanHashesCheck(_disk).ExecuteAsync(Documents, plan);

        Assert.Equal(goesAhead, result.IsSuccess);
        Assert.Equal([Dxvk], _disk.AskedFor);
    }

    [Fact]
    public async Task EveryFileThePlanReliedOn_IsReadAgain_SoWhatIsRememberedIsPutRight()
    {
        _disk.Hashes[Replaced] = "changed-since";
        var replace = new PlanOperation(PlanAction.Replace, Replaced, "ui", null, "u1");
        var move = new PlanOperation(PlanAction.Move, Kept, "hair", null, "h1") { MovedFrom = MovedFrom };
        var copy = new PlanOperation(PlanAction.Copy, "packages/core/override/DAORework/new.dds", "new", null, null);

        var result = await new PlanHashesCheck(_disk).ExecuteAsync(Documents, Plan([replace, move, copy]));

        Assert.True(result.IsSuccess); // A file the plan changes is its writer's to check, as before.
        Assert.Equal([Replaced, MovedFrom], _disk.AskedFor);
    }

    [Fact]
    public async Task AFileThatCanNotBeRead_StopsTheChange()
    {
        _disk.Fail = true;

        Assert.Equal(DiagnosticCodes.ModApplyFailed, (await ApplyAsync(Plan([], new RecordedFile(Kept, "h1", "hair")))).Error!.Code);
    }

    private static ModActivationPlan Plan(IReadOnlyList<PlanOperation> operations, params RecordedFile[] kept) =>
        new ModActivationPlan(["hair"], ["hair"], operations, [], kept.Length, [], [], new ConflictReport([], [], [], [], []))
        {
            NextRecord = new DeploymentRecord(["hair"], kept, []),
        };

    private Task<Result<Core.Mods.Apply.ApplyReport>> ApplyAsync(ModActivationPlan plan) =>
        new ApplyModPlan(new PlanHashesCheck(_disk), new BackUpDeployment(_backups), _stores, new JournaledApplyRunner(_stores, _stores, _stores))
            .ExecuteAsync(new ApplyModPlanRequest(Documents, plan));

    private sealed class FreshHashes : IFreshHashes
    {
        public Dictionary<string, string> Hashes { get; } = new(StringComparer.OrdinalIgnoreCase);

        public List<string> AskedFor { get; } = [];

        public bool Fail { get; set; }

        public Task<Result<IReadOnlyDictionary<string, string>>> ReadAgainAsync(string folder, IReadOnlyList<string> relativePaths, CancellationToken cancellationToken = default)
        {
            AskedFor.AddRange(relativePaths);
            return Task.FromResult(Fail
                ? Result.Failure<IReadOnlyDictionary<string, string>>(new Error(DiagnosticCodes.ModApplyFailed, "locked"))
                : Result.Success<IReadOnlyDictionary<string, string>>(relativePaths.Where(Hashes.ContainsKey).ToDictionary(p => p, p => Hashes[p])));
        }
    }
}
