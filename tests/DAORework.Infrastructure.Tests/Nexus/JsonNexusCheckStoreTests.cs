using System.IO.Abstractions.TestingHelpers;
using DAORework.Application.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Nexus;
using DAORework.Infrastructure.Nexus;
using Microsoft.Extensions.Options;
using Xunit;

namespace DAORework.Infrastructure.Tests.Nexus;

public sealed class JsonNexusCheckStoreTests
{
    private readonly MockFileSystem _fileSystem = new();
    private readonly DaoReworkOptions _options = new() { AppDataDirectory = MockUnixSupport.Path(@"C:\AppData\DAORework") };

    [Fact]
    public async Task Load_BeforeAnythingIsKept_IsNotAllowed()
    {
        Assert.False((await Store().LoadAsync()).Value.Allowed);
    }

    [Fact]
    public async Task Save_ThenLoad_GivesTheAnswersBack()
    {
        var now = new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
        var answer = new NexusAnswer(NexusAnswerKind.Quarantined, now, "Dog 1", 664, IsWithdrawn: true);

        await Store().SaveAsync(new NexusChecks { Allowed = true, AskAgainAtUtc = now, Answers = new Dictionary<string, NexusAnswer> { ["abc"] = answer } });
        var loaded = (await Store().LoadAsync()).Value;

        Assert.True(loaded.Allowed);
        Assert.Equal(now, loaded.AskAgainAtUtc);
        Assert.Equal(answer, loaded.Answers["abc"]);
    }

    [Fact]
    public async Task Load_ADamagedFile_Fails_SoAYesIsNeverGuessed()
    {
        _fileSystem.AddFile(_options.NexusChecksFile, new MockFileData("{ nope"));

        Assert.Equal(DiagnosticCodes.NexusChecksUnreadable, (await Store().LoadAsync()).Error!.Code);
    }

    private JsonNexusCheckStore Store() => new(_fileSystem, Options.Create(_options));
}
