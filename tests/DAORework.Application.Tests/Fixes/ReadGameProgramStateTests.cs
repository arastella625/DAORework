using DAORework.Application.Fixes;
using DAORework.Application.Tests.Fakes;
using Xunit;

namespace DAORework.Application.Tests.Fixes;

/// <summary>Fixes knows Steam's protected copy, and a 4 GB flag set by any tool, before anything is pressed (ADR-0023, M4).</summary>
public sealed class ReadGameProgramStateTests
{
    private const string Install = "D:/Games/Dragon Age";

    private readonly FakeInstallFiles _files = new();

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task SaysWhetherTheGamesProgram_IsSteamsCopy_AndHasTheFlag(bool steam, bool flag)
    {
        _files.Files[LargeAddressAwareFix.ExecutablePath] = TestExecutable.Build(largeAddressAware: flag, steamProtected: steam);

        var result = await new ReadGameProgramState(_files).ExecuteAsync(Install);

        Assert.Equal(new GameProgramState(steam, flag), result.Value);
    }

    [Fact]
    public async Task AProgramThatIsntThere_Fails()
    {
        var result = await new ReadGameProgramState(_files).ExecuteAsync(Install);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task NotAProgram_Fails()
    {
        _files.Files[LargeAddressAwareFix.ExecutablePath] = [1, 2, 3];

        var result = await new ReadGameProgramState(_files).ExecuteAsync(Install);

        Assert.True(result.IsFailure);
    }
}
