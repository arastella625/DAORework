using System.IO.Abstractions.TestingHelpers;
using DAORework.Cli.Composition;
using DAORework.Core.Common;
using Spectre.Console.Cli.Testing;
using Xunit;

namespace DAORework.Cli.Tests;

/// <summary><c>saves put-back</c> and <c>saves recover</c> (ADR-0068 §5): shown first, never without a yes, and settled when stopped.</summary>
public sealed class CliSavesPutBackTests : IDisposable
{
    private const string Profile = "Lyras";
    private const string Old = "the old save";
    private const string New = "the new save";

    private readonly CliTestHost _host = new();
    private readonly string _slot;
    private readonly string _quick;

    public CliSavesPutBackTests()
    {
        var characters = GamePaths.CharactersDirectory(GamePaths.DefaultDocumentsDirectory(_host.KnownFolders.MyDocuments));
        _slot = Path.Combine(characters, "Lyra", "Saves", "Slot_1", "Slot_1.das");
        _quick = Path.Combine(characters, "Lyra", "Saves", "QuickSave", "QuickSave.das");
        _host.Run("init", Profile);
    }

    public void Dispose() => _host.Dispose();

    [Fact]
    public void PutBack_WithYes_ShowsWhatItDoes_DoesIt_AndListMarksTheBackupTakenFirst()
    {
        var backup = BackUpThenPlay();

        var result = PutBack(backup, "--yes");

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Contains("Lyra: 2 saves come back.", result.Output, StringComparison.Ordinal);
        Assert.Contains("1 save in Slot 1 is replaced.", result.Output, StringComparison.Ordinal);
        Assert.Contains("Done: these saves are back in your game.", result.Output, StringComparison.Ordinal);
        Assert.Equal(Old, Read(_slot));
        var marked = Assert.Single(Backups(), line => line.Contains("(from before saves were put back)", StringComparison.Ordinal));
        Assert.Contains("-before.zip", marked, StringComparison.Ordinal);
    }

    [Fact]
    public void PutBack_DryRun_ShowsIt_AndChangesNothing()
    {
        var backup = BackUpThenPlay();

        var result = PutBack(backup, "--dry-run");

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Contains("Replaced: Lyra/Saves/Slot_1/Slot_1.das", result.Output, StringComparison.Ordinal);
        Assert.Contains("Dry run: nothing was changed.", result.Output, StringComparison.Ordinal);
        AssertUntouched();
    }

    [Fact]
    public void PutBack_WithoutYes_WhereItCantAsk_ChangesNothing()
    {
        var result = PutBack(BackUpThenPlay());

        Assert.Equal(ExitCodes.Failure, result.ExitCode);
        Assert.Contains("add --yes", result.Output, StringComparison.Ordinal);
        AssertUntouched();
    }

    [Fact]
    public void PutBack_SavesThatAreTheSame_SaysSo_WithoutAsking()
    {
        var backup = BackUpThenPlay();
        PutBack(backup, "--yes");

        var again = PutBack(backup);

        Assert.Equal(ExitCodes.Success, again.ExitCode);
        Assert.Contains("These saves are already in your game.", again.Output, StringComparison.Ordinal);
        Assert.Equal(2, Backups().Count);
    }

    [Fact]
    public void PutBack_WhileTheGameIsOpen_SaysToCloseIt()
    {
        var backup = BackUpThenPlay();
        _host.Game.ClosedFor = 0;

        var result = PutBack(backup, "--yes");

        Assert.Equal(ExitCodes.Failure, result.ExitCode);
        Assert.Contains("the game is running. Close it, then try again.", result.Output.ReplaceLineEndings(" "), StringComparison.Ordinal);
        AssertUntouched();
    }

    [Fact]
    public void PutBack_ABackupThatIsntThere_SaysSo()
    {
        var result = PutBack("20260101-000000-000-gone.zip", "--yes");

        Assert.Equal(ExitCodes.Failure, result.ExitCode);
        Assert.Contains("There's no backup of that name.", result.Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--finish", Old, "Done: the saves are all back in your game.")]
    [InlineData("--rollback", New, "Done: your saves are as they were before.")]
    public void Recover_AfterOneThatStopped_SettlesItAsChosen(string choice, string slot, string said)
    {
        var backup = BackUpThenPlay();
        _host.Game.ClosedFor = 3; // At the click, before the note, and before the first file.
        var stopped = PutBack(backup, "--yes");
        Assert.Equal(ExitCodes.Failure, stopped.ExitCode);
        Assert.Contains("Run: saves recover --finish, or saves recover --rollback", stopped.Output, StringComparison.Ordinal);
        Assert.Contains("saves recover --finish", _host.Run("saves", "list", Profile).Output, StringComparison.Ordinal);
        _host.Game.ClosedFor = null;

        var recovered = _host.Run("saves", "recover", choice, "-p", Profile);

        Assert.Equal(ExitCodes.Success, recovered.ExitCode);
        Assert.Contains(said, recovered.Output, StringComparison.Ordinal);
        Assert.Equal(slot, Read(_slot));
        Assert.Equal(choice == "--finish", _host.FileSystem.File.Exists(_quick));
        Assert.DoesNotContain("saves recover", _host.Run("saves", "list", Profile).Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Recover_NothingUnfinished_OrNoChoice_Fails()
    {
        var nothing = _host.Run("saves", "recover", "--finish", "-p", Profile);

        Assert.Equal(ExitCodes.Failure, nothing.ExitCode);
        Assert.Contains("There's nothing to settle", nothing.Output, StringComparison.Ordinal);
        Assert.NotEqual(ExitCodes.Success, _host.Run("saves", "recover", "-p", Profile).ExitCode);
    }

    [Fact]
    public void Recover_WhenItCantTellHowFarItGot_NamesTheBackup_AndKeepLetsSavesWorkAgain()
    {
        var backup = BackUpThenPlay();
        _host.Game.ClosedFor = 3; // At the click, before the note, and before the first file.
        PutBack(backup, "--yes");
        _host.Game.ClosedFor = null;
        var note = Assert.Single(_host.FileSystem.AllFiles, path => path.EndsWith("put-back.json", StringComparison.Ordinal));
        _host.FileSystem.File.WriteAllText(note, string.Empty);

        var finish = _host.Run("saves", "recover", "--finish", "-p", Profile);
        Assert.Equal(ExitCodes.Failure, finish.ExitCode);
        Assert.Contains("can't tell how far", finish.Output, StringComparison.Ordinal);
        Assert.Contains("-before.zip", finish.Output, StringComparison.Ordinal);
        Assert.Contains("saves recover --keep", _host.Run("saves", "list", Profile).Output, StringComparison.Ordinal);
        Assert.Equal(ExitCodes.Failure, _host.Run("saves", "backup", Profile).ExitCode);

        var kept = _host.Run("saves", "recover", "--keep", "-p", Profile);

        Assert.Equal(ExitCodes.Success, kept.ExitCode);
        Assert.Contains("Done: your saves stay as they are now.", kept.Output, StringComparison.Ordinal);
        Assert.Equal(New, Read(_slot));
        Assert.DoesNotContain("saves recover", _host.Run("saves", "list", Profile).Output, StringComparison.Ordinal);
        Assert.Equal(ExitCodes.Success, _host.Run("saves", "backup", Profile).ExitCode);
    }

    [Fact]
    public void Recover_WithTwoChoices_Fails()
    {
        var both = _host.Run("saves", "recover", "--finish", "--keep", "-p", Profile);

        Assert.NotEqual(ExitCodes.Success, both.ExitCode);
        Assert.Contains("Choose exactly one", both.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Backup_WithAShortcutAmongTheSaves_NamesWhatItLeftOut()
    {
        _host.FileSystem.AddFile(_slot, new MockFileData(Old));
        _host.FileSystem.AddFile(Path.Combine(Path.GetDirectoryName(_slot)!, "guide.url"), new MockFileData("x")); // A save is in a folder.

        var backup = _host.Run("saves", "backup", Profile);

        Assert.Equal(ExitCodes.Success, backup.ExitCode);
        Assert.Contains("guide.url", backup.Output, StringComparison.Ordinal);
    }

    // A backup of two saves, then one is saved over and the other deleted.
    private string BackUpThenPlay()
    {
        _host.FileSystem.AddFile(_slot, new MockFileData(Old));
        _host.FileSystem.AddFile(_quick, new MockFileData(Old));
        Assert.Equal(ExitCodes.Success, _host.Run("saves", "backup", Profile).ExitCode);
        _host.FileSystem.AddFile(_slot, new MockFileData(New));
        _host.FileSystem.File.Delete(_quick);
        return Path.GetFileName(Assert.Single(Backups()).Trim());
    }

    private CommandAppResult PutBack(string backup, params string[] options) => _host.Run(["saves", "put-back", backup, "-p", Profile, .. options]);

    private List<string> Backups() =>
        [.. _host.Run("saves", "list", Profile).Output.ReplaceLineEndings("\n").Split('\n').Where(line => line.Contains(".zip", StringComparison.Ordinal))];

    private string Read(string path) => _host.FileSystem.File.ReadAllText(path);

    private void AssertUntouched()
    {
        Assert.Equal(New, Read(_slot));
        Assert.False(_host.FileSystem.File.Exists(_quick));
        Assert.Single(Backups());
    }
}
