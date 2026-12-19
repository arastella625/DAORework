using DAORework.App.Tests.Fakes;
using DAORework.App.ViewModels;
using DAORework.Application.Preferences;
using DAORework.Core.Preferences;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>Picking <i>Motion</i> when the preferences file is slow, or can't be read (ADR-0057 §4).</summary>
public sealed class MotionPicksTests
{
    private readonly HeldPreferencesStore _store = new();

    [Fact]
    public async Task QuickPicks_AreSavedOneAfterAnother_AndTheLastIsKept()
    {
        var motion = Motion();
        await motion.LoadAsync(TestContext.Current.CancellationToken);
        var held = new TaskCompletionSource();
        _store.Saving = held.Task;

        motion.Picked = (int)MotionChoice.On;
        motion.Picked = (int)MotionChoice.Off;
        await Task.Delay(100, TestContext.Current.CancellationToken); // Time for the second to begin, were it not to wait.
        Assert.InRange(_store.Saves, 0, 1);

        held.SetResult();
        await motion.Saving;
        Assert.Equal(2, _store.Saves);
        Assert.Equal(MotionChoice.Off, _store.Saved.Motion);
    }

    [Fact]
    public async Task UntilTheFileIsRead_NothingMoves_AndAPickMadeMeanwhileStands()
    {
        _store.Saved = new AppPreferences { Motion = MotionChoice.Off };
        var held = new TaskCompletionSource();
        _store.Reading = held.Task;
        var motion = Motion();
        var loading = motion.LoadAsync(TestContext.Current.CancellationToken);
        await _store.ReadBegan;
        motion.Refresh(); // As the window becoming active does.
        Assert.False(motion.IsWanted);

        motion.Picked = (int)MotionChoice.On;
        held.SetResult();
        await loading;

        Assert.Equal((int)MotionChoice.On, motion.Picked);
        Assert.True(motion.IsWanted);
    }

    [Fact]
    public async Task ASaveThatFails_SaysSo_UntilOneWorks()
    {
        var motion = Motion();
        await motion.LoadAsync(TestContext.Current.CancellationToken);
        _store.IsUnreadable = true;
        motion.Picked = (int)MotionChoice.On;
        await motion.Saving;
        Assert.True(motion.IsError);
        Assert.NotEqual(string.Empty, motion.StatusMessage);

        _store.IsUnreadable = false;
        motion.Picked = (int)MotionChoice.Off;
        await motion.Saving;
        Assert.False(motion.IsError);
        Assert.Equal(string.Empty, motion.StatusMessage);
    }

    private MotionViewModel Motion() =>
        new(new GetPreferences(_store), new SetMotion(_store), new FakeSystemAnimations { AreOn = true }, NullLogger<MotionViewModel>.Instance);
}
