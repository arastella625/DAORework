using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Mods.Library;
using DAORework.Infrastructure.Mods;
using Xunit;

namespace DAORework.Infrastructure.Tests.Mods;

/// <summary>One reading of the Library for a refresh (ADR-0059, P2.6-47).</summary>
public sealed class SharedLibraryReadingTests
{
    private readonly CountingLibrary _library = new();
    private readonly SharedLibraryReading _shared;

    public SharedLibraryReadingTests()
    {
        _shared = new SharedLibraryReading(_library);
    }

    [Fact]
    public async Task OutsideAReading_EachListReadsTheLibrary()
    {
        await _shared.ListAsync();
        await _shared.ListAsync();

        Assert.Equal(2, _library.Lists);
    }

    [Fact]
    public async Task InsideAReading_TheListsShareOneRead_AndAfterItEndsTheLibraryIsReadAgain()
    {
        using (_shared.Begin())
        {
            var first = await _shared.ListAsync();
            Assert.Same(first, await ReadElsewhereInTheFlowAsync());
        }

        await _shared.ListAsync();

        Assert.Equal(2, _library.Lists);
    }

    [Fact]
    public async Task AReadingInsideAnother_EndsWithTheOuterOne()
    {
        using (_shared.Begin())
        {
            using (_shared.Begin())
            {
                await _shared.ListAsync();
            }

            await _shared.ListAsync();
        }

        Assert.Equal(1, _library.Lists);
    }

    [Fact]
    public async Task AddingToTheLibrary_InsideAReading_ReadsItAgainAfter()
    {
        using (_shared.Begin())
        {
            await _shared.ListAsync();
            await _shared.ImportAsync("new.dazip");
            await _shared.ListAsync();
            await _shared.StoreCombinedAsync("chargenmorphcfg.xml", "<x/>");
            await _shared.ListAsync();
        }

        Assert.Equal(3, _library.Lists);
    }

    [Fact]
    public async Task WorkBesideAReading_ReadsTheLibraryItself()
    {
        // Started before the reading, as a player's click is: its flow never had the reading.
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var beside = Task.Run(async () =>
        {
            await release.Task;
            await _shared.ListAsync();
        });

        using (_shared.Begin())
        {
            await _shared.ListAsync();
            release.SetResult();
            await beside;
        }

        Assert.Equal(2, _library.Lists);
    }

    [Fact]
    public async Task WorkStartedInAReading_ReadsTheLibraryItself_OnceTheReadingHasEnded()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task later;
        using (_shared.Begin())
        {
            await _shared.ListAsync();
            later = Task.Run(async () =>
            {
                await release.Task;
                await _shared.ListAsync();
            });
        }

        release.SetResult();
        await later;

        Assert.Equal(2, _library.Lists);
    }

    [Fact]
    public async Task AReadThatFails_IsNotKept()
    {
        _library.FailNext = true;
        using (_shared.Begin())
        {
            await Assert.ThrowsAsync<IOException>(() => _shared.ListAsync());
            await _shared.ListAsync();
            await _shared.ListAsync();
        }

        Assert.Equal(2, _library.Lists);
    }

    private async Task<IReadOnlyList<LibraryEntry>> ReadElsewhereInTheFlowAsync()
    {
        await Task.Yield();
        return await _shared.ListAsync();
    }

    private sealed class CountingLibrary : IModLibrary
    {
        public int Lists { get; private set; }

        public bool FailNext { get; set; }

        public Task<IReadOnlyList<LibraryEntry>> ListAsync(CancellationToken cancellationToken = default)
        {
            Lists++;
            if (FailNext)
            {
                FailNext = false;
                throw new IOException("The library folder can't be read.");
            }

            return Task.FromResult<IReadOnlyList<LibraryEntry>>([]);
        }

        public Task<Result<LibraryImport>> ImportAsync(string sourcePath, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Failure<LibraryImport>(new Error("TEST", "Not imported.")));

        public Task<Result<string>> ReadTextAsync(string modId, string relativePath, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Success(string.Empty));

        public Task<Result<LibraryModFile>> StoreCombinedAsync(string fileName, string text, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Failure<LibraryModFile>(new Error("TEST", "Not kept.")));
    }
}
