using System.IO.Abstractions.TestingHelpers;
using DAORework.Application.Saves;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Apply;
using DAORework.Core.Saves;
using Xunit;
using static DAORework.Infrastructure.Tests.Saves.PutBackRig;

namespace DAORework.Infrastructure.Tests.Saves;

/// <summary>A put-back that stopped, when something it needs to settle has changed since (ADR-0068, amended): no save is lost, and there's always a way out.</summary>
public sealed class SavesPutBackStuckTests : IDisposable
{
    private const string Second = "Second";
    private static readonly string _elsewhere = MockUnixSupport.Path(@"E:\Games\Dragon Age");

    private readonly PutBackRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Finish_WithTheBackupOfTodaysSavesGone_WritesOverNoneOfThem()
    {
        var (_, before) = await _rig.StopAfterAsync(1);
        _rig.FileSystem.File.Delete(Path.Combine(_rig.BackupsFolder, before));
        Assert.False((await _rig.HistoryAsync()).HasBothSets);

        var settled = await _rig.RecoverAsync(RecoveryChoice.Finish);

        Assert.Equal([Slot1], settled.Value.SavedSince.Select(file => file.Path));
        Assert.Equal("slot 1 b", _rig.Saves[Slot1]);
        Assert.Equal("slot 2", _rig.Saves[Slot2]);
        Assert.False((await _rig.HistoryAsync()).IsUnfinished);
    }

    [Fact]
    public async Task ANoteThatCantBeMadeOut_StopsEverythingInPlainWords_AndNamesTheBackupTakenFirst()
    {
        var (backup, before) = await StopWithADamagedNoteAsync();

        var putBacks = await _rig.HistoryAsync();
        Assert.False(putBacks.Unfinished?.CanSettle);
        Assert.Equal(before, putBacks.NewestBefore?.FileName);
        Error?[] refused =
        [
            (await _rig.PlanAsync(backup)).Error,
            (await _rig.RecoverAsync(RecoveryChoice.Finish)).Error,
            (await _rig.RecoverAsync(RecoveryChoice.RollBack)).Error,
            (await _rig.TryBackUpAsync()).Error,
        ];
        Assert.All(refused, error => Assert.Contains("can't tell how far", error?.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ANoteThatCantBeMadeOut_WithTheBackupTakenFirstGoneToo_NeverSaysItsThere()
    {
        var (_, before) = await StopWithADamagedNoteAsync();
        _rig.FileSystem.File.Delete(Path.Combine(_rig.BackupsFolder, before));

        var refused = (await _rig.RecoverAsync(RecoveryChoice.Finish)).Error;

        Assert.DoesNotContain("backup", refused?.Message + refused?.Recommendation, StringComparison.OrdinalIgnoreCase);
        Assert.Null((await _rig.HistoryAsync()).NewestBefore);
    }

    [Fact]
    public async Task Keep_WithANoteThatCantBeMadeOut_ChangesNoSave_AndTheBackupTakenFirstCanBePutBack()
    {
        var (_, before) = await StopWithADamagedNoteAsync();
        var stopped = _rig.Saves;
        _rig.FileSystem.AddFile(_rig.PathOf(Slot1) + SaveBackupEntryRules.UnfinishedSuffix, new("half"));

        Assert.True((await _rig.KeepAsync()).IsSuccess);

        Assert.Equal(stopped, _rig.Saves); // And what was half written is gone.
        Assert.False((await _rig.HistoryAsync()).IsUnfinished);
        Assert.True((await _rig.TryBackUpAsync()).IsSuccess);
        Assert.True((await _rig.PutBackAsync(before)).IsSuccess);
        Assert.Equal("quick 2", _rig.Saves[Quick]);
    }

    [Fact]
    public async Task Keep_WithNothingUnfinished_OrOneThatCanBeSettled_IsRefused()
    {
        Assert.Equal(DiagnosticCodes.SavePutBackUnfinished, (await _rig.KeepAsync()).Error?.Code);

        await _rig.StopAfterAsync(1);

        Assert.Equal(DiagnosticCodes.SavePutBackUnfinished, (await _rig.KeepAsync()).Error?.Code);
        Assert.True((await _rig.HistoryAsync()).Unfinished?.CanSettle);
    }

    [Theory]
    [InlineData(RecoveryChoice.Finish)]
    [InlineData(RecoveryChoice.RollBack)]
    public async Task Recover_AfterAnotherDocumentsFolderIsChosen_WritesNothing_AndNamesTheFolderItWas(RecoveryChoice choice)
    {
        await _rig.StopAfterAsync(1);
        var stopped = _rig.Saves;
        _rig.SaveProfile(_elsewhere);

        var refused = await _rig.RecoverAsync(choice);

        Assert.Equal(DiagnosticCodes.SavePutBackUnfinished, refused.Error?.Code);
        Assert.Contains(Characters, refused.Error?.Cause, StringComparison.Ordinal);
        Assert.DoesNotContain(_rig.FileSystem.AllFiles, path => path.StartsWith(_elsewhere, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(stopped, _rig.Saves);

        _rig.SaveProfile(Path.GetDirectoryName(Characters)!); // Characters is in the documents folder.
        Assert.True((await _rig.RecoverAsync(choice)).IsSuccess);
        Assert.False((await _rig.HistoryAsync()).IsUnfinished);
    }

    [Fact]
    public async Task Keep_AfterAnotherDocumentsFolderIsChosen_LetsSavesWorkThere_UnlessTheOldOneIsInUse()
    {
        await _rig.StopAfterAsync(1);
        var stopped = _rig.Saves;
        _rig.SaveProfile(_elsewhere);
        using (_rig.Lock.TryTake(Characters))
        {
            Assert.Equal(DiagnosticCodes.SavesBusy, (await _rig.KeepAsync()).Error?.Code);
        }

        Assert.True((await _rig.KeepAsync()).IsSuccess);

        Assert.False((await _rig.HistoryAsync()).IsUnfinished);
        Assert.Equal(stopped, _rig.Saves);
        Assert.Empty(_rig.Lock.Taken);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnotherProfileOnTheSameSaves_CantBackThemUpOrPutOthersBack_AndCanSettleIt(bool throughALink)
    {
        var (backup, _) = await _rig.StopAfterAsync(1);
        _rig.SaveProfile(throughALink ? LinkToTheDocuments() : Path.GetDirectoryName(Characters)!, Second); // Characters is in the documents folder.

        Assert.Equal(DiagnosticCodes.SavePutBackUnfinished, (await _rig.TryBackUpAsync(Second)).Error?.Code);
        var plan = await _rig.Get<PlanSavesPutBack>().ExecuteAsync(new PlanSavesPutBackRequest(Second, backup));
        Assert.Equal(DiagnosticCodes.SavePutBackUnfinished, plan.Error?.Code);
        Assert.True((await _rig.HistoryAsync(Second)).Unfinished?.CanSettle);
        if (throughALink)
        {
            return; // The made-up disk keeps a link's files apart from the folder's: SavesFolderOnDiskTests settles through a real one.
        }

        Assert.True((await _rig.RecoverAsync(RecoveryChoice.RollBack, Second)).IsSuccess);

        Assert.Equal(new Dictionary<string, string> { [Quick] = "quick 2", [Slot1] = "slot 1 b", [Slot9] = "slot 9" }, _rig.Saves);
        Assert.False((await _rig.HistoryAsync()).IsUnfinished);
    }

    [Fact]
    public async Task AnotherProfileOnTheSameSaves_IsStoppedByANoteThatCantBeMadeOutToo_AndOneElsewhereIsnt()
    {
        await StopWithADamagedNoteAsync();
        _rig.SaveProfile(Path.GetDirectoryName(Characters)!, Second); // Characters is in the documents folder.
        Assert.Null((await _rig.HistoryAsync(Second)).Unfinished?.Journal);
        Assert.Equal(DiagnosticCodes.SavePutBackUnfinished, (await _rig.TryBackUpAsync(Second)).Error?.Code);

        _rig.SaveProfile(_elsewhere, Second);
        Assert.False((await _rig.HistoryAsync(Second)).IsUnfinished);
    }

    [Fact]
    public async Task AHalfWrittenSave_GoesInNoBackup()
    {
        _rig.Play((Quick, "quick 1"));
        _rig.FileSystem.AddFile(_rig.PathOf(Slot1) + SaveBackupEntryRules.UnfinishedSuffix, new("half"));

        var backup = await _rig.BackUpAsync();

        _rig.Play((Quick, "quick 2"));
        Assert.True((await _rig.PutBackAsync(backup)).IsSuccess);
    }

    private string LinkToTheDocuments()
    {
        var link = MockUnixSupport.Path(@"C:\Documents\Dragon Age");
        _rig.FileSystem.AddDirectory(Path.GetDirectoryName(link)!); // It isn't a root.
        _rig.FileSystem.Directory.CreateSymbolicLink(link, Path.GetDirectoryName(Characters)!); // Characters is in the documents folder.
        return link;
    }

    private async Task<(string Backup, string Before)> StopWithADamagedNoteAsync()
    {
        var stopped = await _rig.StopAfterAsync(1);
        _rig.FileSystem.File.WriteAllText(Path.Combine(_rig.BackupsFolder, "put-back.json"), string.Empty);
        return stopped;
    }
}
