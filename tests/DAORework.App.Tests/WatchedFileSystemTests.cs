using Avalonia.Headless.XUnit;
using DAORework.App.Tests.Fakes;
using DAORework.App.Tests.Themes;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>
/// The made-up disk notes a file reached on the window's thread and no other, by the thread it remembers. The fakes
/// never ask Avalonia's dispatcher: from a read still running after its test, that would take the UI thread while no
/// test owns one, and the next test would fail to start (#336). No test can catch that between tests, so the fakes'
/// sources are read instead.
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

    [AvaloniaFact]
    public async Task TurningWatchingOnInTheBackground_IsRefused()
    {
        var fileSystem = new WatchedFileSystem();

        await Assert.ThrowsAsync<InvalidOperationException>(() => Task.Run(() => fileSystem.Watching = true, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void NoFake_NamesTheDispatcher()
    {
        var fakes = Path.Combine(ViewsUseTokensTests.RepositoryRoot(), "tests", "DAORework.App.Tests", "Fakes");
        var offenders = Directory.EnumerateFiles(fakes, "*.cs", SearchOption.AllDirectories)
            .SelectMany(file => File.ReadLines(file).Select((line, index) => (file, line, index)))
            .Where(entry => !entry.line.TrimStart().StartsWith("//", StringComparison.Ordinal) && entry.line.Contains("Dispatcher.", StringComparison.Ordinal))
            .Select(entry => $"{Path.GetFileName(entry.file)}:{entry.index + 1}: {entry.line.Trim()}")
            .ToList();

        Assert.True(offenders.Count == 0, "A fake may run on a background thread, so it must not touch the dispatcher:\n" + string.Join('\n', offenders));
    }
}
