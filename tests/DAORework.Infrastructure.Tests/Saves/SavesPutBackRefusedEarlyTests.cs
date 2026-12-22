using System.IO.Abstractions.TestingHelpers;
using DAORework.Core.Diagnostics;
using DAORework.Core.Saves;
using Xunit;
using static DAORework.Infrastructure.Tests.Saves.PutBackRig;

namespace DAORework.Infrastructure.Tests.Saves;

/// <summary>What sits among a player's saves and isn't one, or can't be replaced: said before anything is written, by a name the player can find.</summary>
public sealed class SavesPutBackRefusedEarlyTests : IDisposable
{
    private readonly PutBackRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Theory]
    [InlineData("Lyra/guide.url", "x")]
    [InlineData("Lyra/editor.lnk", "x")]
    [InlineData("copy saves.bat", "x")]
    [InlineData("Lyra/renamed.dat", "MZ and the rest of a program")]
    public async Task BackUp_WithAProgramAmongTheSaves_LeavesItOut_NamesIt_AndCanBePutBack(string program, string content)
    {
        _rig.Play((Quick, "quick 1"), (program, content));

        var made = (await _rig.TryBackUpAsync()).Value;

        Assert.Equal([program], made.LeftOut.Select(path => path.Replace(Path.DirectorySeparatorChar, '/')));
        Assert.Equal(1, made.FileCount);
        _rig.Play((Quick, "quick 2"));
        Assert.True((await _rig.PutBackAsync(made.Backup.FileName)).IsSuccess);
        Assert.Equal(new Dictionary<string, string> { [Quick] = "quick 1", [program] = content }, _rig.Saves);
    }

    [Fact]
    public async Task BackUp_WithOnlyAProgram_HasNothingToBackUp()
    {
        _rig.Play(("Lyra/guide.url", "x"));

        Assert.Equal(DiagnosticCodes.SaveBackupNothingToBackUp, (await _rig.TryBackUpAsync()).Error?.Code);
    }

    [Fact]
    public async Task PutBack_WithAShortcutAddedSinceTheBackup_Works_AndUndoGivesExactlyWhatThereWas()
    {
        var backup = await _rig.PlayedOnAsync();
        _rig.Play(("Lyra/guide.url", "x"));
        var before = _rig.Saves;

        Assert.True((await _rig.PutBackAsync(backup)).IsSuccess);
        Assert.Equal("x", _rig.Saves["Lyra/guide.url"]);

        Assert.True((await _rig.PutBackAsync((await _rig.HistoryAsync()).Changes[0].BeforeFile, isUndo: true)).IsSuccess);
        Assert.Equal(before, _rig.Saves);
    }

    [Fact]
    public async Task PutBack_WhereAProgramHasASavesName_IsRefusedAtThePreview_AndNamesIt()
    {
        var backup = await _rig.PlayedOnAsync();
        _rig.Play((Slot1, "MZ and the rest of a program"));

        var refused = (await _rig.PlanAsync(backup)).Error;

        Assert.Contains("Slot_1.das in your saves is a program", refused?.Message, StringComparison.Ordinal);
        Assert.Equal(Slot1, refused?.Cause);
    }

    [Fact]
    public async Task PutBack_OverAReadOnlySave_IsRefusedAtThePreview_AndSaysWhichInAPlayersWords()
    {
        var backup = await _rig.PlayedOnAsync();
        _rig.FileSystem.File.SetAttributes(_rig.PathOf(Slot1), FileAttributes.ReadOnly);

        var refused = (await _rig.PlanAsync(backup)).Error;

        Assert.Contains("Lyra's Slot 1 is read-only", refused?.Message, StringComparison.Ordinal);
        Assert.Equal(Slot1, refused?.Cause);
    }

    [Fact]
    public async Task PutBack_IntoAFolderThatIsALink_IsRefusedAtThePreview()
    {
        _rig.Play((Quick, "quick 1"), ("Morrigan/Saves/Slot_1/Slot_1.das", "m 1"));
        var backup = await _rig.BackUpAsync();
        _rig.FileSystem.Directory.Delete(_rig.PathOf("Morrigan"), recursive: true);
        var elsewhere = MockUnixSupport.Path(@"F:\Morrigan");
        _rig.FileSystem.AddDirectory(elsewhere);
        _rig.FileSystem.Directory.CreateSymbolicLink(_rig.PathOf("Morrigan"), elsewhere);

        Assert.Contains("the folder Morrigan in your saves leads somewhere else", (await _rig.PlanAsync(backup)).Error?.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Undo_FromABackupThatNamesAFileOutsideTheSavesFolder_IsRefused()
    {
        _rig.Play((Quick, "mine"));
        var from = await _rig.BackUpAsync();
        var name = _rig.DropZip(("manifest.json", $$"""{ "schemaVersion": 2, "putBackFrom": "{{from}}", "created": ["../../evil"] }"""), ("Characters/" + Quick, "theirs"));

        Assert.Equal(DiagnosticCodes.SavePutBackFailed, (await _rig.PlanAsync(name, isUndo: true)).Error?.Code);
    }

    [Fact]
    public async Task BackUpNow_AfterPuttingTheOldestBackupBack_KeepsIt_SoThatCanStillBeUndone()
    {
        _rig.Play((Quick, "quick 1"));
        var oldest = await _rig.BackUpAsync();
        for (var later = 1; later < SaveBackupRetention.DefaultKeepLatest; later++)
        {
            _rig.Play((Quick, $"later {later}"));
            await _rig.BackUpAsync();
        }

        Assert.True((await _rig.PutBackAsync(oldest)).IsSuccess);
        await _rig.BackUpAsync();

        var change = (await _rig.HistoryAsync()).Changes[0];
        Assert.True(change.CanUndo);
        Assert.True((await _rig.PutBackAsync(change.BeforeFile, isUndo: true)).IsSuccess);
        Assert.Equal("later 9", _rig.Saves[Quick]);
    }

    [Fact]
    public async Task Undo_CountsOnlyTheSaves_NotWhatIsBesideThem()
    {
        _rig.Play((Slot1, "slot 1"), ("Lyra/portrait.dds", "p"));
        var backup = await _rig.BackUpAsync();
        _rig.FileSystem.Directory.Delete(_rig.PathOf("Lyra"), recursive: true);
        Assert.True((await _rig.PutBackAsync(backup)).IsSuccess);

        var undo = (await _rig.PlanAsync((await _rig.HistoryAsync()).Changes[0].BeforeFile, isUndo: true)).Value;

        Assert.Contains("1 save that came back goes away again.", SavesPutBackText.Lines(undo));
    }
}
