using DAORework.Core.Launching;
using DAORework.Core.Profiles;
using Xunit;

namespace DAORework.Core.Tests.Launching;

public sealed class GameProcessNamesTests
{
    private static readonly RuntimeProfile _profile = new() { Name = "A", GameExecutablePath = @"D:\Games\DAO\bin_ship\DAOrigins_LAA.exe", LauncherExecutablePath = "/games/dao/MyLauncher.exe" };

    [Theory]
    [InlineData("daorigins", true)]
    [InlineData("DAOrigins.exe", true)]
    [InlineData("DAOriginsLauncher", true)]
    [InlineData("DAOriginsLaunch", true)] // All Linux keeps of the launcher's name.
    [InlineData("daorigins_laa", true)]
    [InlineData("MyLauncher.exe", true)]
    [InlineData("daorigins2", false)]
    [InlineData("DAORework", false)]
    [InlineData("explorer", false)]
    public void AnyIsTheGame_KnowsTheProfilesOwnProgramsAndTheOnesTheGameShipsWith(string running, bool isTheGame)
    {
        Assert.Equal(isTheGame, GameProcessNames.AnyIsTheGame(["svchost", running], _profile));
    }

    [Fact]
    public void AnyIsTheGame_AProfileWithNoProgramsNamed_StillKnowsTheGames()
    {
        Assert.True(GameProcessNames.AnyIsTheGame(["daorigins"], new RuntimeProfile { Name = "A" }));
        Assert.False(GameProcessNames.AnyIsTheGame([string.Empty, "idle"], new RuntimeProfile { Name = "A" }));
    }
}
