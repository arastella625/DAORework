using System.Diagnostics;
using Xunit;

namespace DAORework.FaultInjection.Tests.Gate;

/// <summary>A link to a folder, beside it: a junction on Windows, as moving Documents leaves, since anyone may make one. Disposing removes only the link.</summary>
internal sealed class FolderLink : IDisposable
{
    public FolderLink(string folder)
    {
        Path = folder + " link";
        if (!OperatingSystem.IsWindows())
        {
            Directory.CreateSymbolicLink(Path, folder);
            return;
        }

        using var made = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{Path}\" \"{folder}\"") { CreateNoWindow = true, RedirectStandardOutput = true });
        Assert.NotNull(made);
        made.WaitForExit();
        Assert.Equal(0, made.ExitCode);
    }

    public string Path { get; }

    // By itself, before the folder it's in is cleared: that is refused over a junction.
    public void Dispose()
    {
        if (Directory.Exists(Path))
        {
            Directory.Delete(Path);
        }
    }
}
