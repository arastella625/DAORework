using DAORework.Application.Fixes;
using DAORework.Application.Tests.Fakes;
using Xunit;

namespace DAORework.Application.Tests.Fixes;

/// <summary>Fixes knows Steam's protected copy before anything is pressed (ADR-0023, M4).</summary>
public sealed class ReadSteamProtectionTests
{
    private const string Install = "D:/Games/Dragon Age";

    private readonly FakeInstallFiles _files = new();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SaysWhetherTheGamesProgram_IsSteamsProtectedCopy(bool steam)
    {
        _files.Files[LargeAddressAwareFix.ExecutablePath] = TestExecutable.Build(steamProtected: steam);

        var result = await new ReadSteamProtection(_files).ExecuteAsync(Install);

        Assert.Equal(steam, result.Value);
    }

    [Fact]
    public async Task AProgramThatIsntThere_Fails()
    {
        var result = await new ReadSteamProtection(_files).ExecuteAsync(Install);

        Assert.True(result.IsFailure);
    }
}
