using System.Security.Cryptography;
using System.Text;
using DAORework.Application.Mods.Apply;
using DAORework.Application.Mods.Library;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Conflicts;
using DAORework.Core.Mods.Planning;
using Xunit;

namespace DAORework.Application.Tests.Mods.Library;

/// <summary>Keeping one copy of a mod only changes the record, so the files it will name are read again first (ADR-0062 §3).</summary>
public sealed class RecordSwapTests
{
    private const string Documents = "C:/Docs";
    private const string Hair = "packages/core/override/DAORework/hair/hair.dds";

    private static readonly DeploymentRecord _both = new(["copy", "kept"], [new RecordedFile(Hair, Sha("of the copy"), "copy")], []);

    private readonly InMemoryDeploymentStores _stores = new();
    private readonly FakeInstallFiles _disk = new();

    [Theory]
    [InlineData("of the kept", true)]
    [InlineData("of the copy", false)]
    public async Task Check_AFileTheRecordWouldGiveTheKeptCopy_MustReallyBeIts(string onDisk, bool goesAhead)
    {
        await _stores.SaveAsync(Documents, _both);
        _disk.Files[Hair] = Encoding.UTF8.GetBytes(onDisk);
        var plan = new ModActivationPlan(["copy", "kept"], ["kept"], [], [], 1, [], [], new ConflictReport([], [], [], [], []))
        {
            CurrentRecord = _both,
            NextRecord = new DeploymentRecord(["kept"], [new RecordedFile(Hair, Sha("of the kept"), "kept")], []),
        };

        var result = await new RecordSwap(_stores, _stores, new PlanHashesCheck(_disk)).CheckAsync(Documents, plan);

        Assert.Equal(goesAhead ? null : DiagnosticCodes.ModApplyFailed, result.Error?.Code);
    }

    private static string Sha(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
