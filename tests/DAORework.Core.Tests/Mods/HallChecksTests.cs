using DAORework.Core.Diagnostics;
using DAORework.Core.Mods;
using Xunit;

namespace DAORework.Core.Tests.Mods;

/// <summary>The Hall's three lanterns, read from the first check of the game (ADR-0072 §2).</summary>
public sealed class HallChecksTests
{
    [Fact]
    public void For_ACleanCheck_LightsAllThree_InOrder()
    {
        var checks = HallChecks.For([new(DiagnosticSeverity.Info, DiagnosticCodes.ProfileValid, "Fine.")]);

        Assert.Equal(["Your game", "Your saves and mods", "Nothing in the way"], checks.Select(check => check.Name));
        Assert.All(checks, check => Assert.True(check.Passed));
        Assert.Equal(3, HallChecks.Lit(checks));
    }

    [Theory]
    [InlineData(DiagnosticCodes.InstallDirectoryMissing, 0)]
    [InlineData(DiagnosticCodes.InstallDirectoryNotFound, 0)]
    [InlineData(DiagnosticCodes.GameExecutableMissing, 0)]
    [InlineData(DiagnosticCodes.GameExecutableNotFound, 0)]
    [InlineData(DiagnosticCodes.DocumentsDirectoryNotFound, 1)]
    [InlineData(DiagnosticCodes.DocumentsNotTheGames, 1)]
    [InlineData(DiagnosticCodes.ModDocumentsNotSet, 1)]
    [InlineData(DiagnosticCodes.DirectXRuntimeMissing, 2)]
    public void For_AnError_PutsOutItsLantern_AndLitStopsThere(string code, int lantern)
    {
        var checks = HallChecks.For([new(DiagnosticSeverity.Error, code, "Wrong.")]);

        Assert.Equal(lantern, checks.ToList().FindIndex(check => !check.Passed));
        Assert.Single(checks, check => !check.Passed);
        Assert.Equal(lantern, HallChecks.Lit(checks));
    }

    [Theory]
    [InlineData(DiagnosticCodes.DocumentsDirectoryNotFound, 1)]
    [InlineData(DiagnosticCodes.DocumentsDirectoryElsewhere, 1)]
    [InlineData(DiagnosticCodes.DocumentsNotTheGames, 1)]
    [InlineData(DiagnosticCodes.ProtonPrefixMissing, 1)]
    [InlineData(DiagnosticCodes.DirectXRuntimeMissing, 2)]
    [InlineData(DiagnosticCodes.VcRedistMissing, 2)]
    [InlineData(DiagnosticCodes.SteamExecutablePatched, 2)]
    public void For_AWarningThatMakesItUntrue_PutsOutItsLantern(string code, int lantern)
    {
        var checks = HallChecks.For([new(DiagnosticSeverity.Warning, code, "Missing.")]);

        Assert.Equal(lantern, checks.ToList().FindIndex(check => !check.Passed));
        Assert.Single(checks, check => !check.Passed);
        Assert.Equal(lantern, HallChecks.Lit(checks));
    }

    [Theory]
    [InlineData(DiagnosticCodes.DocumentsOneDriveRedirected)] // The folder is there, and the player may never clear it.
    [InlineData(DiagnosticCodes.OverrideDirectoryNotFound)]
    [InlineData(DiagnosticCodes.LargeAddressAwareDisabled)]
    [InlineData(DiagnosticCodes.SavesMany)]
    public void For_AWarningThePlayerCanPlayWith_PutsNothingOut(string code)
    {
        var checks = HallChecks.For([new(DiagnosticSeverity.Warning, code, "Maybe.")]);

        Assert.Equal(3, HallChecks.Lit(checks));
    }

    [Theory]
    [InlineData(DiagnosticCodes.DocumentsDirectoryNotFound)]
    [InlineData(DiagnosticCodes.DirectXRuntimeMissing)]
    public void For_OnlyInfo_PutsNothingOut(string code)
    {
        var checks = HallChecks.For([new(DiagnosticSeverity.Info, code, "Fine.")]);

        Assert.Equal(3, HallChecks.Lit(checks));
    }

    [Fact]
    public void Lit_StopsAtTheFirstThatFails_ThoughALaterOnePasses()
    {
        var checks = HallChecks.For([new(DiagnosticSeverity.Error, DiagnosticCodes.DocumentsDirectoryNotFound, "Wrong.")]);

        Assert.True(checks[2].Passed);
        Assert.Equal(1, HallChecks.Lit(checks));
    }
}
