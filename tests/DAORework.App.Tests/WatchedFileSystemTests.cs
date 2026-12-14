using Avalonia.Headless.XUnit;
using DAORework.App.Tests.Fakes;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>
/// The made-up disk notes a file reached on the window's thread and no other, by the thread it remembers rather than
/// by asking Avalonia (#336).
/// </summary>
public sealed class WatchedFileSystemTests
{
    [AvaloniaFact]
    public async Task AFileReachedInTheBackground_IsNotNoted()
    {
        var fileSystem = new WatchedFileSystem { Watching = true };

        await Task.Run(() => fileSystem.File.Exists("a.txt"), TestContext.Current.CancellationToken);

        Assert.Empty(fileSystem.OnWindowThread);
    }

    [AvaloniaFact]
    public void AFileReachedOnTheWindowsThread_IsNoted()
    {
        var fileSystem = new WatchedFileSystem { Watching = true };

        _ = fileSystem.File.Exists("a.txt");

        Assert.NotEmpty(fileSystem.OnWindowThread);
    }
}
