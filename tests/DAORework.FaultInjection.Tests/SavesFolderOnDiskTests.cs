using System.Diagnostics;
using DAORework.Application.Common;
using DAORework.FaultInjection.Tests.Gate;
using DAORework.Infrastructure.Saves;
using Microsoft.Extensions.Options;
using Xunit;

namespace DAORework.FaultInjection.Tests;

/// <summary>What only a real disk shows about the lock on a saves folder (ADR-0068, amended): another process holds it, a kill lets it go, and a link leads to the same one.</summary>
public sealed class SavesFolderOnDiskTests : IDisposable
{
    private const string Second = "Second";

    private readonly SavesGate _gate = new();
    private string? _link;

    public void Dispose()
    {
        if (_link is not null)
        {
            Directory.Delete(_link); // First, and by itself: clearing the folder it's in is refused over a junction.
        }

        _gate.Dispose();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhileSomethingElseHasTheSavesFolder_EveryCommandThatWritesIsRefused(bool throughALink)
    {
        AddSecondProfile(throughALink);
        using (HoldTheFolder())
        {
            foreach (var profile in new[] { GateFixtures.Profile, Second })
            {
                AssertBusy(["saves", "backup", profile]);
                AssertBusy(["saves", "recover", "--finish", "-p", profile]);
            }

            AssertBusy(["saves", "put-back", _gate.Backup, "-p", GateFixtures.Profile, "--yes"]);
        }

        Assert.Equal(_gate.Before, _gate.State());
        Assert.Equal(0, _gate.PutBack().ExitCode);
        Assert.Equal(_gate.After, _gate.State());
    }

    [Fact]
    public async Task AfterAKill_TheFolderIsFree_AndAnotherProfileThroughALinkSeesAndSettlesIt()
    {
        AddSecondProfile(throughALink: true);
        int writes;
        using (var whole = new SavesGate())
        {
            writes = (await whole.PutBackAsync(ChildCli.NeverKill)).Writes;
        }

        Assert.True((await _gate.PutBackAsync(writes - 1)).Killed);
        Assert.True(_gate.IsUnfinished);
        using (var free = HoldTheFolder())
        {
            Assert.NotNull(free);
        }

        var backup = _gate.Run(["saves", "backup", Second]);
        Assert.NotEqual(0, backup.ExitCode);
        Assert.Contains("saves recover", _gate.Run(["saves", "list", Second]).Output, StringComparison.Ordinal);

        var settled = _gate.Run(["saves", "recover", "--rollback", "-p", Second]);

        Assert.True(settled.ExitCode == 0, settled.Output);
        Assert.Equal(_gate.Before, _gate.State());
        Assert.False(_gate.IsUnfinished);
        Assert.Empty(_gate.Leftovers());
    }

    private IDisposable? HoldTheFolder() =>
        new FileSavesFolderLock(new System.IO.Abstractions.FileSystem(), Options.Create(new DaoReworkOptions { AppDataDirectory = _gate.AppData })).TryTake(_gate.Characters);

    private void AssertBusy(string[] command)
    {
        var refused = _gate.Run(command);
        Assert.NotEqual(0, refused.ExitCode);
        Assert.Contains("already backing up", refused.Output.ReplaceLineEndings(" "), StringComparison.Ordinal);
    }

    private void AddSecondProfile(bool throughALink)
    {
        var documents = Path.GetDirectoryName(_gate.Characters)!; // Characters is in the documents folder.
        if (throughALink)
        {
            documents = _link = Link(documents);
        }

        Assert.Equal(0, _gate.Run(["init", Second]).ExitCode);
        Assert.Equal(0, _gate.Run(["profile", "set-path", Second, "documents", documents]).ExitCode);
    }

    // A junction on Windows, as moving Documents leaves: unlike a symbolic link, anyone may make one.
    private static string Link(string folder)
    {
        var link = folder + " link";
        if (!OperatingSystem.IsWindows())
        {
            Directory.CreateSymbolicLink(link, folder);
            return link;
        }

        using var made = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{folder}\"") { CreateNoWindow = true, RedirectStandardOutput = true });
        Assert.NotNull(made);
        made.WaitForExit();
        Assert.Equal(0, made.ExitCode);
        return link;
    }
}
