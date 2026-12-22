using DAORework.Application.Saves;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Diagnostics;
using DAORework.Core.Profiles;
using DAORework.Core.Saves;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DAORework.Application.Tests.Saves;

/// <summary>The backup taken before a put-back (ADR-0068 §3) is read again before a save is touched: undoing depends on it.</summary>
public sealed class BackUpBeforePutBackTests
{
    private const string Quick = "Lyra/Saves/QuickSave/QuickSave.das";
    private const string Slot = "Lyra/Saves/Slot_1/Slot_1.das";

    private readonly FakeSaveBackupStore _store = new();

    [Fact]
    public async Task Execute_ItHoldsWhatIsReplacedAndRemoved_IsKept()
    {
        Assert.True((await new BackUpBeforePutBack(_store, new FakeOpenBackup((Quick, "today"), (Slot, "copy")), NullLogger<BackUpBeforePutBack>.Instance).ExecuteAsync(Work())).IsSuccess);

        Assert.Single(_store.Backups);
    }

    [Theory]
    [InlineData("saved meanwhile", "copy")]
    [InlineData("today", "saved meanwhile")]
    public async Task Execute_ASaveWasWrittenWhileItWasMade_Fails_AndLeavesNoBackup(string quick, string slot)
    {
        var made = await new BackUpBeforePutBack(_store, new FakeOpenBackup((Quick, quick), (Slot, slot)), NullLogger<BackUpBeforePutBack>.Instance).ExecuteAsync(Work());

        Assert.False(made.IsSuccess);
        Assert.Empty(_store.Backups);
    }

    [Fact]
    public async Task Execute_ASaveIsMissingFromIt_Fails()
    {
        Assert.False((await new BackUpBeforePutBack(_store, new FakeOpenBackup((Quick, "today")), NullLogger<BackUpBeforePutBack>.Instance).ExecuteAsync(Work())).IsSuccess);
    }

    [Fact]
    public async Task Execute_ItCantBeUsed_AndCantBeRemovedAgain_StillSaysWhy()
    {
        _store.CantDelete = true;

        var made = await new BackUpBeforePutBack(_store, new FakeOpenBackup(), NullLogger<BackUpBeforePutBack>.Instance).ExecuteAsync(Work());

        Assert.Equal(DiagnosticCodes.SavePutBackChanged, made.Error?.Code);
    }

    private static OpenPutBack Work()
    {
        var plan = new SavesPutBackPlan
        {
            BackupFile = "a.zip",
            MadeAtUtc = DateTimeOffset.UnixEpoch,
            Writes = [new PutBackFile(new SaveBackupEntry(Quick, 1, DateTimeOffset.UnixEpoch), "backup", "today")],
            Removals = [new PutBackRemoval(Slot, "copy")],
        };
        return new OpenPutBack(new SavesFolder(new RuntimeProfile { Name = "A" }, TestPaths.Root("Characters"), TestPaths.Root("Characters"), null), new FakeOpenBackup(), plan, [], []);
    }
}
