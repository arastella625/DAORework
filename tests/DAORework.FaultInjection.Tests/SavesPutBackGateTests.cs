using DAORework.FaultInjection.Tests.Gate;
using Xunit;

namespace DAORework.FaultInjection.Tests;

/// <summary>
/// Putting saves back, killed before each of its writes (ADR-0014, ADR-0068): what stopped part way settles to exactly the
/// saves there were or exactly the backup's, whichever is chosen, and nothing half written is left.
/// </summary>
public sealed class SavesPutBackGateTests
{
    private static readonly ParallelOptions _everyProcessor = new() { MaxDegreeOfParallelism = Environment.ProcessorCount };

    [Fact]
    public async Task PutBack_KilledBeforeAnyWrite_SettlesBothWays()
    {
        var writes = await WritesAsync();
        var journals = 0;
        await Parallel.ForEachAsync(Enumerable.Range(0, writes * 2), _everyProcessor, async (point, _) =>
        {
            var (write, finish) = (point / 2, point % 2 == 0);
            using var gate = new SavesGate();
            var killed = await gate.PutBackAsync(write);
            Assert.True(killed.Killed, $"Not killed before write {write}: {killed.Output}");
            if (gate.IsUnfinished)
            {
                Interlocked.Increment(ref journals);
                AssertSettled(gate, gate.Recover(finish), finish, killed);
                return;
            }

            // Stopped before it had started: nothing was touched, and doing it again does it all.
            Assert.True(gate.Before.SequenceEqual(gate.State()), $"{killed.KilledBefore}: {FolderState.Diff(gate.Before, gate.State())}");
            AssertSettled(gate, gate.PutBack(), finished: true, killed);
        });

        Assert.True(writes >= 20, $"Only {writes} writes: the scenario hardly writes.");
        Assert.True(journals >= 20, $"Only {journals} kills left something to settle.");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Recovery_KilledBeforeAnyWrite_CanBeRunAgain(bool finish)
    {
        // The most each has to do: finishing one that had only just started, and going back from one that was all but done.
        var stop = finish ? await FirstUnfinishedAsync() : await WritesAsync() - 1;
        int writes;
        using (var gate = new SavesGate())
        {
            await gate.PutBackAsync(stop);
            var clean = await gate.RecoverAsync(ChildCli.NeverKill, finish);
            Assert.True(clean.ExitCode == 0 && clean.Writes >= 10, clean.Output);
            writes = clean.Writes;
        }

        await Parallel.ForEachAsync(Enumerable.Range(0, writes), _everyProcessor, async (write, _) =>
        {
            using var gate = new SavesGate();
            await gate.PutBackAsync(stop);
            var killed = await gate.RecoverAsync(write, finish);
            Assert.True(killed.Killed && gate.IsUnfinished, $"Not left to settle before write {write}: {killed.Output}");

            AssertSettled(gate, gate.Recover(finish), finish, killed);
        });
    }

    private static void AssertSettled(SavesGate gate, CliOutcome outcome, bool finished, KilledRun killed)
    {
        var expected = finished ? gate.After : gate.Before;
        Assert.True(outcome.ExitCode == 0, $"{killed.KilledBefore}: {outcome.Output}");
        Assert.True(expected.SequenceEqual(gate.State()), $"{killed.KilledBefore}: {FolderState.Diff(expected, gate.State())}");
        Assert.False(gate.IsUnfinished, killed.KilledBefore);
        Assert.True(gate.IsUndone == !finished, $"{killed.KilledBefore}: History {(finished ? "lost" : "still shows")} the put-back.");
        Assert.True(gate.Leftovers().Count == 0, $"{killed.KilledBefore}: {string.Join(", ", gate.Leftovers())}");
    }

    private static async Task<int> WritesAsync()
    {
        using var gate = new SavesGate();
        var clean = await gate.PutBackAsync(ChildCli.NeverKill);
        Assert.True(clean.ExitCode == 0, clean.Output);
        Assert.Equal(gate.After, gate.State());
        return clean.Writes;
    }

    private static async Task<int> FirstUnfinishedAsync()
    {
        for (var write = 0; ; write++)
        {
            using var gate = new SavesGate();
            Assert.True((await gate.PutBackAsync(write)).Killed, "No kill left anything to finish.");
            if (gate.IsUnfinished)
            {
                return write;
            }
        }
    }
}
