using DAORework.App.ViewModels;
using DAORework.Application.Abstractions;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>The Mods tab's refreshes run one at a time, in the order asked, each in a reading of the Library (ADR-0061).</summary>
public sealed class PanelRefreshesTests
{
    private readonly CountingReading _reading = new();

    [Fact]
    public async Task ARefreshAskedForDuringAnother_WaitsForItToEnd()
    {
        var refreshes = new PanelRefreshes(_reading);
        var first = new TaskCompletionSource();
        var order = new List<string>();

        var running = refreshes.RunAsync(async () =>
        {
            order.Add("first starts");
            await first.Task;
            order.Add("first ends");
        });
        var next = refreshes.RunAsync(() =>
        {
            order.Add("second");
            return Task.CompletedTask;
        });
        Assert.Equal(["first starts"], order);

        first.SetResult();
        await Task.WhenAll(running, next);

        Assert.Equal(["first starts", "first ends", "second"], order);
        Assert.Equal(2, _reading.Opened);
    }

    [Fact]
    public async Task ARefreshAskedForInsideAnother_RunsAtOnce_AsPartOfIt()
    {
        var refreshes = new PanelRefreshes(_reading);
        var ran = false;

        await refreshes.RunAsync(() => refreshes.RunAsync(() =>
        {
            ran = true;
            return Task.CompletedTask;
        }));

        Assert.True(ran);
        Assert.Equal(1, _reading.Opened);
    }

    [Fact]
    public async Task WorkARefreshStarted_ThatAsksForOneAfterItEnds_WaitsItsTurn()
    {
        var refreshes = new PanelRefreshes(_reading);
        var later = new TaskCompletionSource();
        var next = new TaskCompletionSource();
        var order = new List<string>();
        Task? outliving = null;

        await refreshes.RunAsync(() =>
        {
            outliving = Task.Run(async () =>
            {
                await later.Task;
                await refreshes.RunAsync(() =>
                {
                    order.Add("asked for by work that outlived its refresh");
                    return Task.CompletedTask;
                });
            });
            return Task.CompletedTask;
        });
        var running = refreshes.RunAsync(async () =>
        {
            await next.Task;
            order.Add("the refresh running now");
        });

        later.SetResult();
        await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.Empty(order);

        next.SetResult();
        await Task.WhenAll(running, outliving!);
        Assert.Equal(["the refresh running now", "asked for by work that outlived its refresh"], order);
    }

    [Fact]
    public async Task ARefreshThatFailed_StillLetsTheNextRun_AndItsCallerHearsWhy()
    {
        var refreshes = new PanelRefreshes(_reading);
        var ran = false;

        var failed = refreshes.RunAsync(() => Task.FromException(new InvalidOperationException("broken")));
        var next = refreshes.RunAsync(() =>
        {
            ran = true;
            return Task.CompletedTask;
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => failed);
        await next;
        Assert.True(ran);
    }

    private sealed class CountingReading : ILibraryReading
    {
        public int Opened { get; private set; }

        public IDisposable Begin()
        {
            Opened++;
            return new Closed();
        }

        private sealed class Closed : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }
}
