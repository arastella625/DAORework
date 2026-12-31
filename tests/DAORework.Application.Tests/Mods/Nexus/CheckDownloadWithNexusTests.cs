using DAORework.Application.Abstractions;
using DAORework.Application.Mods.Nexus;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Nexus;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DAORework.Application.Tests.Mods.Nexus;

/// <summary>When Nexus is asked, and what is kept (ADR-0074 §1 and §4).</summary>
public sealed class CheckDownloadWithNexusTests : INexusFileLookup, INexusCheckStore
{
    private static readonly DownloadedFile _download = new("Dog-664-1.zip", "abc", 500);

    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero));
    private readonly List<string> _asked = [];
    private readonly CheckDownloadWithNexus _check;
    private Action _whileAsking = () => { };
    private NexusChecks _kept = new() { Allowed = true };
    private Result<NexusReply> _reply = Result.Success(new NexusReply([new NexusFile("dragonage", 664, "Dog", "1", 500, 1) { ScanStatus = "VERIFIED" }]));

    public CheckDownloadWithNexusTests()
    {
        _check = new CheckDownloadWithNexus(this, this, _clock);
    }

    [Fact]
    public async Task WithoutAYes_NothingIsSent()
    {
        _kept = new NexusChecks();

        var result = await _check.ExecuteAsync(_download);

        Assert.Equal(DiagnosticCodes.NexusNotAllowed, result.Error!.Code);
        Assert.Empty(_asked);
    }

    [Fact]
    public async Task OnePress_IsOneRequestWithTheMd5_AndTheAnswerIsKeptWithItsDate()
    {
        var result = await _check.ExecuteAsync(_download);

        Assert.Equal(["abc"], _asked);
        Assert.Equal(new NexusAnswer(NexusAnswerKind.ScanPassed, _clock.GetUtcNow(), "Dog 1", 664), result.Value);
        Assert.Equal(result.Value, _kept.Answers["abc"]);
    }

    [Fact]
    public async Task ToldToSlowDown_ItDoesNotAskAgainBeforeThen()
    {
        var answers = _reply;
        _reply = Result.Success(new NexusReply([], TimeSpan.FromMinutes(11)));
        var told = await _check.ExecuteAsync(_download);
        _reply = answers;
        _clock.Advance(TimeSpan.FromMinutes(5));
        var early = await _check.ExecuteAsync(_download);
        var askedEarly = _asked.Count;
        _clock.Advance(TimeSpan.FromMinutes(6));
        var later = await _check.ExecuteAsync(_download);

        Assert.Equal("Nexus asked us to slow down. Try again in 11 minutes.", told.Error!.Message);
        Assert.Equal("Nexus asked us to slow down. Try again in 6 minutes.", early.Error!.Message);
        Assert.Equal(1, askedEarly);
        Assert.True(later.IsSuccess);
    }

    [Fact]
    public async Task NoAnswer_KeepsWhatNexusSaidBefore()
    {
        await _check.ExecuteAsync(_download);
        var before = _kept;
        _reply = Result.Failure<NexusReply>(new Error(DiagnosticCodes.NexusUnreachable, "Couldn't reach Nexus. Try again later."));

        var result = await _check.ExecuteAsync(_download);

        Assert.Equal(DiagnosticCodes.NexusUnreachable, result.Error!.Code);
        Assert.Same(before, _kept);
    }

    [Fact]
    public async Task TurnedOffWhileNexusAnswers_ItStaysOff()
    {
        _whileAsking = () => _kept = _kept with { Allowed = false };

        await _check.ExecuteAsync(_download);

        Assert.False(_kept.Allowed);
        Assert.Single(_kept.Answers);
    }

    [Fact]
    public async Task TurningItOff_KeepsTheAnswers()
    {
        await _check.ExecuteAsync(_download);

        await new SetNexusAllowed(this).ExecuteAsync(allowed: false);

        Assert.False(_kept.Allowed);
        Assert.Single(_kept.Answers);
    }

    Task<Result<NexusReply>> INexusFileLookup.FindAsync(string md5, CancellationToken cancellationToken)
    {
        _asked.Add(md5);
        _whileAsking();
        return Task.FromResult(_reply);
    }

    Task<Result<NexusChecks>> INexusCheckStore.LoadAsync(CancellationToken cancellationToken) => Task.FromResult(Result.Success(_kept));

    Task INexusCheckStore.SaveAsync(NexusChecks checks, CancellationToken cancellationToken)
    {
        _kept = checks;
        return Task.CompletedTask;
    }
}
