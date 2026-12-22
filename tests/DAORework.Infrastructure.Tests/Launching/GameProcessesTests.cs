using System.Diagnostics;
using DAORework.Core.Profiles;
using DAORework.Infrastructure.Launching;
using Xunit;

namespace DAORework.Infrastructure.Tests.Launching;

public sealed class GameProcessesTests
{
    [Fact]
    public void IsGameRunning_SeesAProgramThatIsRunning_AndNotOneThatIsnt()
    {
        using var self = Process.GetCurrentProcess(); // These tests stand in for the game.

        Assert.True(new GameProcesses().IsGameRunning(new RuntimeProfile { GameExecutablePath = self.ProcessName }));
        var playing = Process.GetProcessesByName("daorigins").Length + Process.GetProcessesByName("DAOriginsLauncher").Length > 0; // Whoever runs these may be.
        Assert.Equal(playing, new GameProcesses().IsGameRunning(new RuntimeProfile { GameExecutablePath = Guid.NewGuid().ToString("N") }));
    }
}
